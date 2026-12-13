using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public static class AppointmentProtection
{
    // Korunmasi gereken randevulari getir
    public static IQueryable<Appointment> GetProtectedAppointments(
        ApplicationDbContext context)
    {
        var now = AppointmentRules.GetClinicNow();

        return context.Appointments.Where(a =>
            a.EndTime > now &&
            (a.Status == AppointmentStatus.Pending ||
             a.Status == AppointmentStatus.Approved));
    }

    // Randevu yeni musaitlik saatlerine uygun mu?
    public static bool IsCoveredByAvailability(
        Appointment appointment,
        IEnumerable<VeterinarianAvailability> availabilities)
    {
        var date = DateOnly.FromDateTime(
            appointment.StartTime);

        var coveredUntil = appointment.StartTime;

        var dailyAvailabilities = availabilities
            .Where(a =>
                a.IsActive &&
                a.DayOfWeek == date.DayOfWeek)
            .OrderBy(a => a.StartTime);

        foreach (var availability in dailyAvailabilities)
        {
            var start = date.ToDateTime(
                availability.StartTime);

            var end = date.ToDateTime(
                availability.EndTime);

            if (start <= coveredUntil &&
                end > coveredUntil)
            {
                coveredUntil = end;
            }

            if (coveredUntil >= appointment.EndTime)
            {
                return true;
            }
        }

        return false;
    }
}