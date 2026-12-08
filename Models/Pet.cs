using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public class Pet : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvanın türü zorunludur.")]
    [StringLength(50)]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvanın ırkı zorunludur.")]
    [StringLength(100)]
    public string Breed { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly BirthDate { get; set; }

    [Range(typeof(decimal), "0.01", "1000",
        ErrorMessage = "Geçerli bir kilo değeri giriniz.")]
    public decimal Weight { get; set; }

    [StringLength(20)]
    public string? Gender { get; set; }

    [StringLength(300)]
    public string? PhotoPath { get; set; }

    public IdentityUser? Owner { get; set; }

    public ICollection<Vaccination> Vaccinations
        { get; set; } = new List<Vaccination>();

    public ICollection<Appointment> Appointments
        { get; set; } = new List<Appointment>();

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (BirthDate == default ||
            BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Geçerli bir doğum tarihi giriniz.",
                new[] { nameof(BirthDate) });
        }
    }
}