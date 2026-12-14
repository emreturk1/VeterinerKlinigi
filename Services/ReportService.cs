using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class ReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Klinik raporunu olustur
    public async Task<(ClinicReportDto? Report, string? Error)>
        GetClinicReportAsync(
            DateOnly? startDate,
            DateOnly? endDate)
    {
        var today = DateOnly.FromDateTime(
            AppointmentRules.GetClinicNow());

        // Tarih girilmediyse mevcut ayi kullan
        if (!startDate.HasValue && !endDate.HasValue)
        {
            startDate = new DateOnly(
                today.Year,
                today.Month,
                1);

            endDate = startDate.Value
                .AddMonths(1)
                .AddDays(-1);
        }

        // Tarihler birlikte girilmeli
        if (!startDate.HasValue || !endDate.HasValue)
        {
            return (null,
                "Başlangıç ve bitiş tarihi birlikte seçilmelidir.");
        }

        // Tarih siralamasi kontrolu
        if (startDate.Value > endDate.Value)
        {
            return (null,
                "Başlangıç tarihi bitiş tarihinden sonra olamaz.");
        }

        // Rapor araligini sinirla
        if (endDate.Value.DayNumber -
            startDate.Value.DayNumber > 365)
        {
            return (null,
                "En fazla 366 günlük rapor oluşturabilirsiniz.");
        }

        if (endDate.Value == DateOnly.MaxValue)
        {
            return (null, "Geçersiz bitiş tarihi.");
        }

        var start = startDate.Value.ToDateTime(
            TimeOnly.MinValue);

        var endExclusive = endDate.Value
            .AddDays(1)
            .ToDateTime(TimeOnly.MinValue);

        // Tarih araligindaki gerekli verileri getir
        var appointments = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.StartTime >= start &&
                a.StartTime < endExclusive)
            .Select(a => new
            {
                a.Id,

                a.ServiceId,
                ServiceName = a.Service!.Name,

                a.VeterinarianId,
                VeterinarianName = a.Veterinarian!.FullName,

                a.StartTime,
                a.Status,
                a.Price
            })
            .ToListAsync();

        // Sadece tamamlanan randevular
        var completedAppointments = appointments
            .Where(a =>
                a.Status == AppointmentStatus.Completed)
            .ToList();

        // Hizmet bazli gruplama
        var serviceReports = appointments
            .GroupBy(a => new
            {
                a.ServiceId,
                a.ServiceName
            })
            .Select(group => new ServiceReportDto
            {
                ServiceId = group.Key.ServiceId,

                ServiceName = group.Key.ServiceName,

                TotalAppointments = group.Count(),

                CompletedAppointments = group.Count(a =>
                    a.Status == AppointmentStatus.Completed),

                Revenue = group
                    .Where(a =>
                        a.Status == AppointmentStatus.Completed)
                    .Sum(a => a.Price)
            })
            .OrderByDescending(s => s.TotalAppointments)
            .ThenBy(s => s.ServiceName)
            .ToList();

        // Veteriner bazli gruplama
        var veterinarianReports = appointments
            .GroupBy(a => new
            {
                a.VeterinarianId,
                a.VeterinarianName
            })
            .Select(group => new VeterinarianReportDto
            {
                VeterinarianId = group.Key.VeterinarianId,

                VeterinarianName = group.Key.VeterinarianName,

                TotalAppointments = group.Count(),

                CompletedAppointments = group.Count(a =>
                    a.Status == AppointmentStatus.Completed),

                Revenue = group
                    .Where(a =>
                        a.Status == AppointmentStatus.Completed)
                    .Sum(a => a.Price)
            })
            .OrderByDescending(v => v.TotalAppointments)
            .ThenBy(v => v.VeterinarianName)
            .ToList();

        // Aylik gelirleri hesapla
        var monthlyReports = new List<MonthlyRevenueDto>();

        var currentMonth = new DateOnly(
            startDate.Value.Year,
            startDate.Value.Month,
            1);

        var lastMonth = new DateOnly(
            endDate.Value.Year,
            endDate.Value.Month,
            1);

        while (true)
        {
            var monthAppointments = completedAppointments
                .Where(a =>
                    a.StartTime.Year == currentMonth.Year &&
                    a.StartTime.Month == currentMonth.Month)
                .ToList();

            monthlyReports.Add(new MonthlyRevenueDto
            {
                Month = currentMonth.ToString(
                    "yyyy-MM",
                    CultureInfo.InvariantCulture),

                CompletedAppointments = monthAppointments.Count,

                Revenue = monthAppointments.Sum(a => a.Price)
            });

            if (currentMonth == lastMonth)
            {
                break;
            }

            currentMonth = currentMonth.AddMonths(1);
        }

        // Genel klinik raporunu olustur
        var report = new ClinicReportDto
        {
            StartDate = startDate.Value,

            EndDate = endDate.Value,

            TotalAppointments = appointments.Count,

            PendingAppointments = appointments.Count(a =>
                a.Status == AppointmentStatus.Pending),

            ApprovedAppointments = appointments.Count(a =>
                a.Status == AppointmentStatus.Approved),

            RejectedAppointments = appointments.Count(a =>
                a.Status == AppointmentStatus.Rejected),

            CompletedAppointments = completedAppointments.Count,

            CancelledAppointments = appointments.Count(a =>
                a.Status == AppointmentStatus.Cancelled),

            TotalRevenue = completedAppointments.Sum(a => a.Price),

            Services = serviceReports,

            Veterinarians = veterinarianReports,

            MonthlyRevenue = monthlyReports
        };

        return (report, null);
    }
}