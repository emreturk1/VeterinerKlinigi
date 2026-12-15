namespace VeterinerKlinigi.DTOs;

// Veterinerin uygun randevu saatleri
public class McpVeterinarianAvailabilityDto
{
    public int VeterinarianId { get; set; }

    public string VeterinarianName { get; set; } = string.Empty;

    public List<string> Slots { get; set; } = new();

    public string? Message { get; set; }
}

// Secilen hizmete ait uygunluk bilgileri
public class McpAvailabilityDto
{
    public int PetId { get; set; }

    public int ServiceId { get; set; }

    public DateOnly Date { get; set; }

    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public List<McpVeterinarianAvailabilityDto> Veterinarians
        { get; set; } = new();
}

// Olusturulan randevunun bilgileri
public class McpAppointmentCreatedDto
{
    public int AppointmentId { get; set; }

    public int PetId { get; set; }

    public int ServiceId { get; set; }

    public int VeterinarianId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public decimal Price { get; set; }

    public int Status { get; set; }

    public string Message { get; set; } = string.Empty;
}