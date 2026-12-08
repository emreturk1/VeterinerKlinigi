using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class ClinicWorkingHour : IValidatableObject
{
    public int Id { get; set; }

    public int ClinicId { get; set; }

    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly OpeningTime { get; set; }

    public TimeOnly ClosingTime { get; set; }

    public bool IsClosed { get; set; }

    public Clinic? Clinic { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (!IsClosed && ClosingTime <= OpeningTime)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(ClosingTime) });
        }
    }
}