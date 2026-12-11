using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinigi.ViewModels;

public class VaccinationFormViewModel
{
    [BindNever]
    public int? Id { get; set; }

    [BindNever]
    public int PetId { get; set; }

    [BindNever]
    [ValidateNever]
    public string PetName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Aşının Yapıldığı Tarih")]
    public DateOnly? VaccinationDate { get; set; } =
        DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Aşı Notları")]
    public string? Notes { get; set; }
}