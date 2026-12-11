using SkiaSharp;

namespace VeterinerKlinigi.Services;

public class PetPhotoService
{
    public const long MaxFileSize = 5 * 1024 * 1024;

    private readonly string _uploadFolder;
    private readonly ILogger<PetPhotoService> _logger;

    private static readonly string[] AllowedExtensions =
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    public PetPhotoService(
        IWebHostEnvironment environment,
        ILogger<PetPhotoService> logger)
    {
        _uploadFolder = Path.Combine(
            environment.ContentRootPath,
            "App_Data",
            "PetPhotos");

        _logger = logger;
    }

    // Fotograf yukleme
    public async Task<string> SaveAsync(IFormFile file)
    {
        if (file.Length == 0)
        {
            throw new InvalidDataException(
                "Boş dosya yüklenemez.");
        }

        if (file.Length > MaxFileSize)
        {
            throw new InvalidDataException(
                "Fotoğraf boyutu en fazla 5 MB olabilir.");
        }

        var extension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension))
        {
            throw new InvalidDataException(
                "Yalnızca JPG, JPEG, PNG ve WEBP yüklenebilir.");
        }

        using var buffer = new MemoryStream();

        await file.CopyToAsync(buffer);

        buffer.Position = 0;

        // Dosyanin gercek resim olup olmadigini kontrol et
        using var codec = SKCodec.Create(buffer);

        if (codec == null)
        {
            throw new InvalidDataException(
                "Geçerli bir resim dosyası seçiniz.");
        }

        bool validFormat = codec.EncodedFormat ==
                               SKEncodedImageFormat.Jpeg ||
                           codec.EncodedFormat ==
                               SKEncodedImageFormat.Png ||
                           codec.EncodedFormat ==
                               SKEncodedImageFormat.Webp;

        if (!validFormat)
        {
            throw new InvalidDataException(
                "Desteklenmeyen resim formatı.");
        }

        int width = codec.Info.Width;
        int height = codec.Info.Height;

        // Asiri buyuk resimleri engelle
        if (width <= 0 ||
            height <= 0 ||
            width > 6000 ||
            height > 6000 ||
            (long)width * height > 20000000)
        {
            throw new InvalidDataException(
                "Fotoğrafın çözünürlüğü çok yüksek.");
        }

        var info = new SKImageInfo(
            width,
            height,
            SKColorType.Rgba8888,
            SKAlphaType.Premul);

        using var bitmap = new SKBitmap(info);

        if (bitmap.GetPixels() == IntPtr.Zero)
        {
            throw new InvalidDataException(
                "Fotoğraf işlenemedi.");
        }

        var decodeResult = codec.GetPixels(
            info,
            bitmap.GetPixels());

        if (decodeResult != SKCodecResult.Success)
        {
            throw new InvalidDataException(
                "Fotoğraf bozuk veya geçersiz.");
        }

        // Resmi yeniden JPEG olarak kodla
        using var image = SKImage.FromBitmap(bitmap);

        using var encoded = image.Encode(
            SKEncodedImageFormat.Jpeg,
            85);

        if (encoded == null)
        {
            throw new InvalidDataException(
                "Fotoğraf dönüştürülemedi.");
        }

        Directory.CreateDirectory(_uploadFolder);

        // Orijinal dosya adini kullanma
        var fileName = Guid.NewGuid().ToString("N") + ".jpg";

        var filePath = Path.Combine(
            _uploadFolder,
            fileName);

        try
        {
            await using var stream = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write);

            encoded.SaveTo(stream);

            return fileName;
        }
        catch
        {
            Delete(fileName);
            throw;
        }
    }

    // Guvenli dosya yolu olustur
    private string? GetSafePath(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        if (fileName != Path.GetFileName(fileName) ||
            Path.GetExtension(fileName) != ".jpg" ||
            !Guid.TryParseExact(
                Path.GetFileNameWithoutExtension(fileName),
                "N",
                out _))
        {
            return null;
        }

        return Path.Combine(_uploadFolder, fileName);
    }

    // Fotograf dosyasini okumak icin ac
    public Stream? OpenRead(string? fileName)
    {
        var path = GetSafePath(fileName);

        if (path == null)
        {
            return null;
        }

        try
        {
            return new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    // Fotograf dosyasini sil
    public void Delete(string? fileName)
    {
        var path = GetSafePath(fileName);

        if (path == null)
        {
            return;
        }

        try
        {
            File.Delete(path);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(
                ex,
                "Fotoğraf dosyası silinemedi.");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(
                ex,
                "Fotoğraf silme yetkisi bulunamadı.");
        }
    }
}