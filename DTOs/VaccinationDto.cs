namespace VeterinerKlinigi.DTOs;

public class VaccinationDto
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public string VaccineName { get; set; } = string.Empty;

    public DateOnly VaccinationDate { get; set; }

    public DateOnly? NextDoseDate { get; set; }

    public string? Notes { get; set; }
}

public class VaccinationCalendarDto
{
    public int PetId { get; set; }

    public string PetName { get; set; } = string.Empty;

    public List<VaccinationDto> History { get; set; } = new();

    public List<VaccinationDto> Upcoming { get; set; } = new();

    public List<VaccinationDto> Overdue { get; set; } = new();
}