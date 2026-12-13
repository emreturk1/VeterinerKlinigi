using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

public class VeterinarianDashboardViewModel
{
    public int TotalPatients { get; set; }

    public int TodayAppointmentsCount { get; set; }

    public int PendingAppointments { get; set; }

    public int ApprovedAppointments { get; set; }

    public int CompletedAppointments { get; set; }

    public List<Appointment> TodayAppointments { get; set; } = new();
}