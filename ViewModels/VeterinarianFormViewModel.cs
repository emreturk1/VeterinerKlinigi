using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinigi.ViewModels;

public class VeterinarianFormViewModel
{
    [BindNever]
    public int? Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [StringLength(256)]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 6,
        ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [Display(Name = "Şifre")]
    public string? Password { get; set; }

    [DataType(DataType.Password)]
    [Compare(nameof(Password),
        ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre Tekrarı")]
    public string? ConfirmPassword { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(1000)]
    [Display(Name = "Biyografi")]
    public string? Biography { get; set; }

    [Display(Name = "Veteriner Aktif")]
    public bool IsActive { get; set; } = true;

    public List<int> SelectedSpecialtyIds { get; set; } = new();

    public List<int> SelectedServiceIds { get; set; } = new();

    [BindNever]
    [ValidateNever]
    public List<SelectListItem> SpecialtyOptions { get; set; } = new();

    [BindNever]
    [ValidateNever]
    public List<SelectListItem> ServiceOptions { get; set; } = new();
}