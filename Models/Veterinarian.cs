using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public class Veterinarian
{
    public int Id { get; set; }

    public int ClinicId { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Veteriner adı zorunludur.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(1000)]
    public string? Biography { get; set; }

    public bool IsActive { get; set; } = true;

    public Clinic? Clinic { get; set; }

    public IdentityUser? User { get; set; }

    public ICollection<VeterinarianSpecialty> VeterinarianSpecialties
        { get; set; } = new List<VeterinarianSpecialty>();

    public ICollection<VeterinarianService> VeterinarianServices
        { get; set; } = new List<VeterinarianService>();

    public ICollection<VeterinarianAvailability> Availabilities
        { get; set; } = new List<VeterinarianAvailability>();
}