using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigi.ViewModels;

public class ServiceFormViewModel
{
    [BindNever]
    public int? Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Hizmet Açıklaması")]
    public string? Description { get; set; }

    [Range(1, 1440,
        ErrorMessage = "Hizmet süresi 1-1440 dakika arasında olmalıdır.")]
    [Display(Name = "Hizmet Süresi (Dakika)")]
    public int DurationMinutes { get; set; } = 30;

    [Required(ErrorMessage = "Hizmet ücreti zorunludur.")]
    [RegularExpression(
        @"^(?:[0-9]{1,6}(?:[.,][0-9]{1,2})?|1000000(?:[.,]0{1,2})?)$",
        ErrorMessage = "0-1000000 TL arasında geçerli bir ücret giriniz.")]
    [Display(Name = "Hizmet Ücreti (TL)")]
    public string Price { get; set; } = string.Empty;

    [Display(Name = "Hizmet Aktif")]
    public bool IsActive { get; set; } = true;
}