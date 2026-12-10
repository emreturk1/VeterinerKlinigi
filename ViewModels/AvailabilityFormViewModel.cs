using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinigi.ViewModels;

public class AvailabilityFormViewModel
{
    [BindNever]
    public int? Id { get; set; }

    [BindNever]
    public int VeterinarianId { get; set; }

    [BindNever]
    [ValidateNever]
    public string VeterinarianName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [EnumDataType(typeof(DayOfWeek))]
    [Display(Name = "Gün")]
    public DayOfWeek? Day { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly? StartTime { get; set; } = new TimeOnly(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly? EndTime { get; set; } = new TimeOnly(12, 0);

    [Display(Name = "Aktif Müsaitlik")]
    public bool IsActive { get; set; } = true;

    public static string GetDayName(DayOfWeek day)
    {
        return day switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            DayOfWeek.Sunday => "Pazar",
            _ => "Bilinmeyen"
        };
    }
}