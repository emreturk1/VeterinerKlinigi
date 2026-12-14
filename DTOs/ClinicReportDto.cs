namespace VeterinerKlinigi.DTOs;

// Hizmet bazli rapor
public class ServiceReportDto
{
    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public int TotalAppointments { get; set; }

    public int CompletedAppointments { get; set; }

    public decimal Revenue { get; set; }
}

// Veteriner bazli rapor
public class VeterinarianReportDto
{
    public int VeterinarianId { get; set; }

    public string VeterinarianName { get; set; } = string.Empty;

    public int TotalAppointments { get; set; }

    public int CompletedAppointments { get; set; }

    public decimal Revenue { get; set; }
}

// Aylik gelir raporu
public class MonthlyRevenueDto
{
    public string Month { get; set; } = string.Empty;

    public int CompletedAppointments { get; set; }

    public decimal Revenue { get; set; }
}

// Genel klinik raporu
public class ClinicReportDto
{
    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public int TotalAppointments { get; set; }

    public int PendingAppointments { get; set; }

    public int ApprovedAppointments { get; set; }

    public int RejectedAppointments { get; set; }

    public int CompletedAppointments { get; set; }

    public int CancelledAppointments { get; set; }

    public decimal TotalRevenue { get; set; }

    public List<ServiceReportDto> Services { get; set; } = new();

    public List<VeterinarianReportDto> Veterinarians { get; set; } = new();

    public List<MonthlyRevenueDto> MonthlyRevenue { get; set; } = new();
}