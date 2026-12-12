using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinigi.ViewModels;

public class AppointmentFormViewModel
{
    [BindNever]
    public int? Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Range(1, int.MaxValue)]
    [Display(Name = "Evcil Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Range(1, int.MaxValue)]
    [Display(Name = "Hizmet")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    [Range(1, int.MaxValue)]
    [Display(Name = "Veteriner Hekim")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Randevu saati seçiniz.")]
    [DataType(DataType.Time)]
    [Display(Name = "Randevu Saati")]
    public TimeOnly? StartTime { get; set; }

    [StringLength(500)]
    [Display(Name = "Randevu Notu")]
    public string? OwnerNote { get; set; }

    [BindNever]
    [ValidateNever]
    public List<SelectListItem> PetOptions { get; set; } = new();

    [BindNever]
    [ValidateNever]
    public List<SelectListItem> ServiceOptions { get; set; } = new();
}