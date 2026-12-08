using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Service
{
    public int Id { get; set; }

    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(1, 1440,
        ErrorMessage = "Hizmet süresi 1-1440 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0", "1000000",
        ErrorMessage = "Geçerli bir hizmet ücreti giriniz.")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public Clinic? Clinic { get; set; }
}