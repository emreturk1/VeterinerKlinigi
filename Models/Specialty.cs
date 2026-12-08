using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Specialty
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public ICollection<VeterinarianSpecialty> VeterinarianSpecialties
        { get; set; } = new List<VeterinarianSpecialty>();
}