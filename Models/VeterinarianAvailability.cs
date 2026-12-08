using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class VeterinarianAvailability : IValidatableObject
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }

    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public bool IsActive { get; set; } = true;

    public Veterinarian? Veterinarian { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(EndTime) });
        }
    }
}