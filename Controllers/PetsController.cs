using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = RoleNames.Uye)]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _context;
private readonly UserManager<IdentityUser> _userManager;
private readonly PetPhotoService _photoService;

public PetsController(
    ApplicationDbContext context,
    UserManager<IdentityUser> userManager,
    PetPhotoService photoService)
{
    _context = context;
    _userManager = userManager;
    _photoService = photoService;
}

    // Sadece giris yapan kullanicinin hayvanlarini getir
    private IQueryable<Pet> OwnedPets()
    {
        var userId = _userManager.GetUserId(User);

        return _context.Pets
            .Where(x => userId != null &&
                        x.OwnerId == userId);
    }

    // Evcil hayvanlari listele
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var pets = await OwnedPets()
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View(pets);
    }

    // Hayvan detaylarini goster
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var pet = await OwnedPets()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (pet == null)
        {
            return NotFound();
        }

        return View(pet);
    }

    // Yeni hayvan ekleme veya duzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return View("Form", new PetFormViewModel());
        }

        var pet = await OwnedPets()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id.Value);

        if (pet == null)
        {
            return NotFound();
        }

        var model = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,

            Weight = pet.Weight.ToString(
                "0.00",
                CultureInfo.InvariantCulture),

            Gender = pet.Gender
        };

        return View("Form", model);
    }

    // Hayvan olustur veya guncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        [FromRoute] int? id,
        PetFormViewModel input)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Forbid();
        }

        input.Id = id;

        Pet? pet = null;

        // Duzenlenen hayvanin sahibini kontrol et
        if (id.HasValue)
        {
            pet = await OwnedPets()
                .FirstOrDefaultAsync(x => x.Id == id.Value);

            if (pet == null)
            {
                return NotFound();
            }
        }

        if (!ModelState.IsValid)
        {
            return View("Form", input);
        }

        // Dogum tarihi kontrolu
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (input.BirthDate == null ||
            input.BirthDate == DateOnly.MinValue ||
            input.BirthDate > today)
        {
            ModelState.AddModelError(
                nameof(input.BirthDate),
                "Geçerli bir doğum tarihi giriniz. " +
                "Doğum tarihi gelecekte olamaz.");
        }

        // Kilo bilgisini decimal turune donustur
        var weightText = input.Weight.Trim()
            .Replace(',', '.');

        bool validWeight = decimal.TryParse(
            weightText,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out decimal weight);

        if (!validWeight ||
            weight < 0.01m ||
            weight > 1000m)
        {
            ModelState.AddModelError(
                nameof(input.Weight),
                "Kilo 0,01 ile 1000 kg arasında olmalıdır.");
        }

        // Hayvan turunu kontrol et
        string[] allowedSpecies =
        {
            "Kedi",
            "Köpek",
            "Kuş",
            "Tavşan",
            "Hamster",
            "Sürüngen",
            "Diğer"
        };

        if (!allowedSpecies.Contains(input.Species))
        {
            ModelState.AddModelError(
                nameof(input.Species),
                "Geçerli bir hayvan türü seçiniz.");
        }

        // Cinsiyet bilgisini kontrol et
        if (!string.IsNullOrEmpty(input.Gender) &&
            input.Gender != "Erkek" &&
            input.Gender != "Dişi" &&
            input.Gender != "Bilinmiyor")
        {
            ModelState.AddModelError(
                nameof(input.Gender),
                "Geçerli bir cinsiyet seçiniz.");
        }

        if (!ModelState.IsValid)
        {
            return View("Form", input);
        }

        bool isNew = pet == null;

        if (pet == null)
        {
            pet = new Pet
            {
                OwnerId = userId
            };

            _context.Pets.Add(pet);
        }

        // Yalnizca izin verilen alanlari guncelle
        pet.Name = input.Name.Trim();
        pet.Species = input.Species;
        pet.Breed = input.Breed.Trim();
        pet.BirthDate = input.BirthDate!.Value;
        pet.Weight = weight;
        pet.Gender = input.Gender;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Evcil hayvan kaydedilemedi. " +
                "Lütfen bilgileri kontrol ediniz.");

            return View("Form", input);
        }

        TempData["SuccessMessage"] = isNew
            ? "Evcil hayvan başarıyla oluşturuldu."
            : "Evcil hayvan bilgileri başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // Evcil hayvan silme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var pet = await OwnedPets()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (pet == null)
        {
            return NotFound();
        }

        // Hayvana ait randevulari kontrol et
        bool hasAppointments = await _context.Appointments
            .AnyAsync(x => x.PetId == id);

        if (hasAppointments)
        {
            TempData["ErrorMessage"] =
                "Bu hayvana ait randevu kayıtları bulunmaktadır. " +
                "Randevu geçmişi nedeniyle hayvan silinemez.";

            return RedirectToAction(nameof(Index));
        }

        // Hayvana ait asi kayitlarini kontrol et
        bool hasVaccinations = await _context.Vaccinations
            .AnyAsync(x => x.PetId == id);

        if (hasVaccinations)
        {
            TempData["ErrorMessage"] =
                "Bu hayvana ait aşı kayıtları bulunmaktadır. " +
                "Aşı geçmişi nedeniyle hayvan silinemez.";

            return RedirectToAction(nameof(Index));
        }
        var photoPath = pet.PhotoPath;
        _context.Pets.Remove(pet);

        try
        {
            await _context.SaveChangesAsync();
            _photoService.Delete(photoPath);

            TempData["SuccessMessage"] =
                "Evcil hayvan başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "Evcil hayvan ilişkili kayıtlar nedeniyle silinemedi.";
        }

        return RedirectToAction(nameof(Index));
    }
    // Evcil hayvan fotografini goruntule
[HttpGet]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public async Task<IActionResult> Photo(int id)
{
    var pet = await OwnedPets()
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.Id == id);

    if (pet == null ||
        string.IsNullOrEmpty(pet.PhotoPath))
    {
        return NotFound();
    }

    var stream = _photoService.OpenRead(pet.PhotoPath);

    if (stream == null)
    {
        return NotFound();
    }

    Response.Headers["X-Content-Type-Options"] = "nosniff";

    return File(stream, "image/jpeg");
}
// Evcil hayvan fotografi yukle veya degistir
[HttpPost]
[ValidateAntiForgeryToken]
[RequestSizeLimit(6 * 1024 * 1024)]
[RequestFormLimits(
    MultipartBodyLengthLimit = 6 * 1024 * 1024)]
public async Task<IActionResult> UploadPhoto(
    [FromRoute] int id,
    IFormFile? photo)
{
    var pet = await OwnedPets()
        .FirstOrDefaultAsync(x => x.Id == id);

    if (pet == null)
    {
        return NotFound();
    }

    if (photo == null || photo.Length == 0)
    {
        TempData["ErrorMessage"] =
            "Lütfen bir fotoğraf seçiniz.";

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    string? newPhoto = null;

    try
    {
        newPhoto = await _photoService.SaveAsync(photo);

        var oldPhoto = pet.PhotoPath;

        pet.PhotoPath = newPhoto;

        await _context.SaveChangesAsync();

        // Yeni fotograf kaydedildikten sonra eskisini sil
        _photoService.Delete(oldPhoto);

        TempData["SuccessMessage"] =
            "Fotoğraf başarıyla kaydedildi.";
    }
    catch (InvalidDataException ex)
    {
        TempData["ErrorMessage"] = ex.Message;
    }
    catch (DbUpdateException)
    {
        _photoService.Delete(newPhoto);

        TempData["ErrorMessage"] =
            "Fotoğraf bilgisi veritabanına kaydedilemedi.";
    }
    catch (IOException)
    {
        _photoService.Delete(newPhoto);

        TempData["ErrorMessage"] =
            "Fotoğraf dosyası kaydedilemedi.";
    }
    catch (UnauthorizedAccessException)
    {
        TempData["ErrorMessage"] =
            "Fotoğraf klasörüne yazma izni bulunamadı.";
    }

    return RedirectToAction(
        nameof(Details),
        new { id });
}
// Evcil hayvan fotografini kaldir
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> RemovePhoto(
    [FromRoute] int id)
{
    var pet = await OwnedPets()
        .FirstOrDefaultAsync(x => x.Id == id);

    if (pet == null)
    {
        return NotFound();
    }

    var oldPhoto = pet.PhotoPath;

    pet.PhotoPath = null;

    try
    {
        await _context.SaveChangesAsync();

        _photoService.Delete(oldPhoto);

        TempData["SuccessMessage"] =
            "Fotoğraf başarıyla kaldırıldı.";
    }
    catch (DbUpdateException)
    {
        TempData["ErrorMessage"] =
            "Fotoğraf kaldırılamadı.";
    }

    return RedirectToAction(
        nameof(Details),
        new { id });
}
}