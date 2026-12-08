namespace VeterinerKlinigi.Models;

public class VeterinarianSpecialty
{
    public int VeterinarianId { get; set; }

    public int SpecialtyId { get; set; }

    public Veterinarian? Veterinarian { get; set; }

    public Specialty? Specialty { get; set; }
}