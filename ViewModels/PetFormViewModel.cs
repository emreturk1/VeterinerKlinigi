using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigi.ViewModels;

public class PetFormViewModel
{
    [BindNever]
    public int? Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Hayvanın Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan türü zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Hayvan Türü")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Irkı")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [RegularExpression(
        @"^(?!0{1,3}(?:[.,]0{1,2})?$)(?:[0-9]{1,3}(?:[.,][0-9]{1,2})?|1000(?:[.,]0{1,2})?)$",
        ErrorMessage = "0,01 ile 1000 arasında geçerli bir kilo giriniz.")]
    [Display(Name = "Kilosu (kg)")]
    public string Weight { get; set; } = string.Empty;

    [StringLength(20)]
    [Display(Name = "Cinsiyet")]
    public string? Gender { get; set; }
}