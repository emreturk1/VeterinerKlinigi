using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Appointment : IValidatableObject
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public int VeterinarianId { get; set; }

    public int ServiceId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    [Range(1, 1440)]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal Price { get; set; }

    [EnumDataType(typeof(AppointmentStatus))]
    public AppointmentStatus Status { get; set; }
        = AppointmentStatus.Pending;

    [StringLength(1000)]
    public string? OwnerNote { get; set; }

    [StringLength(2000)]
    public string? ExaminationNote { get; set; }

    [StringLength(500)]
    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    public Pet? Pet { get; set; }

    public Veterinarian? Veterinarian { get; set; }

    public Service? Service { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (StartTime == default || EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Randevu başlangıç ve bitiş saatleri geçersiz.",
                new[] { nameof(StartTime), nameof(EndTime) });
        }
        else if (EndTime - StartTime !=
                 TimeSpan.FromMinutes(DurationMinutes))
        {
            yield return new ValidationResult(
                "Randevu süresi başlangıç ve bitiş saatleriyle uyuşmuyor.",
                new[] { nameof(DurationMinutes) });
        }
    }
}