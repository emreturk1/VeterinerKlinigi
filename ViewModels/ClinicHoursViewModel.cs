using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels;

public class ClinicHoursViewModel
{
    public List<ClinicDayInput> Days { get; set; } = new();
}

public class ClinicDayInput
{
    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek Day { get; set; }

    [DataType(DataType.Time)]
    public TimeOnly OpeningTime { get; set; }

    [DataType(DataType.Time)]
    public TimeOnly ClosingTime { get; set; }

    public bool IsClosed { get; set; }

    public string DayName => Day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => "Bilinmeyen"
    };
}