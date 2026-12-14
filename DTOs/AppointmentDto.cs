namespace VeterinerKlinigi.DTOs;

public class AppointmentDto
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public string PetName { get; set; } = string.Empty;

    public int VeterinarianId { get; set; }

    public string VeterinarianName { get; set; } = string.Empty;

    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public int Status { get; set; }

    public string? OwnerNote { get; set; }

    public string? ExaminationNote { get; set; }

    public string? RejectionReason { get; set; }
}