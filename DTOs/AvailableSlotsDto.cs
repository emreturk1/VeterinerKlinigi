namespace VeterinerKlinigi.DTOs;

public class AvailableSlotsDto
{
    public int PetId { get; set; }

    public int ServiceId { get; set; }

    public int VeterinarianId { get; set; }

    public DateOnly Date { get; set; }

    public List<string> Slots { get; set; } = new();
}