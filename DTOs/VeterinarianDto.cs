namespace VeterinerKlinigi.DTOs;

public class VeterinarianDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class ServiceVeterinariansDto
{
    public int ServiceId { get; set; }

    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public List<VeterinarianDto> Veterinarians { get; set; } = new();
}