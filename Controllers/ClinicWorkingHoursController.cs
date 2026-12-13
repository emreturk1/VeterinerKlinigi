using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class ClinicWorkingHoursController : Controller
{
    private readonly ApplicationDbContext _context;

    private static readonly DayOfWeek[] WeekDays =
    {
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    };

    public ClinicWorkingHoursController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var clinic = await _context.Clinics
            .AsNoTracking()
            .Include(x => x.WorkingHours)
            .SingleOrDefaultAsync();

        if (clinic == null)
        {
            return RedirectToAction("Index", "Clinics");
        }

        var model = new ClinicHoursViewModel();

        foreach (var day in WeekDays)
        {
            var existingHour = clinic.WorkingHours
                .FirstOrDefault(x => x.DayOfWeek == day);

            model.Days.Add(new ClinicDayInput
            {
                Day = day,

                OpeningTime = existingHour?.OpeningTime
                    ?? new TimeOnly(9, 0),

                ClosingTime = existingHour?.ClosingTime
                    ?? new TimeOnly(
                        day == DayOfWeek.Saturday ? 14 : 18, 0),

                IsClosed = existingHour?.IsClosed
                    ?? (day == DayOfWeek.Sunday)
            });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        ClinicHoursViewModel input)
    {
        // Haftanin yedi gununun eksiksiz gelmesi gerekir.
        if (input.Days == null ||
            input.Days.Count != 7 ||
            input.Days.Any(x => x == null) ||
            !input.Days.Select(x => x.Day)
                .SequenceEqual(WeekDays))
        {
            return BadRequest("Geçersiz çalışma programı.");
        }

        if (!ModelState.IsValid)
        {
            return View("Index", input);
        }

        // Acilis ve kapanis saatlerinin kontrolu
        for (int i = 0; i < input.Days.Count; i++)
        {
            var day = input.Days[i];

            if (!day.IsClosed &&
                day.ClosingTime <= day.OpeningTime)
            {
                ModelState.AddModelError(
                    $"Days[{i}].ClosingTime",
                    "Kapanış saati açılış saatinden sonra olmalıdır.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View("Index", input);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var clinic = await _context.Clinics
            .Include(x => x.WorkingHours)
            .SingleOrDefaultAsync();

        if (clinic == null)
        {
            return RedirectToAction("Index", "Clinics");
        }

        // Mevcut veteriner musaitliklerini kontrol et
        var availabilities =
            await _context.VeterinarianAvailabilities
                .Where(x => x.IsActive &&
                    x.Veterinarian!.ClinicId == clinic.Id)
                .ToListAsync();

        foreach (var availability in availabilities)
        {
            var day = input.Days.Single(
                x => x.Day == availability.DayOfWeek);

            if (day.IsClosed ||
                availability.StartTime < day.OpeningTime ||
                availability.EndTime > day.ClosingTime)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"{day.DayName} günü için mevcut veteriner " +
                    "müsaitlikleri yeni çalışma saatlerine uymuyor. " +
                    "Önce veteriner programını düzenleyiniz.");

                return View("Index", input);
            }
        }

        // Calisma saatlerini kaydet veya guncelle

        // Mevcut randevulari klinik saati degisikliklerinden koru
var protectedAppointments = await AppointmentProtection
    .GetProtectedAppointments(_context)
    .AsNoTracking()
    .Where(a => a.Veterinarian!.ClinicId == clinic.Id)
    .ToListAsync();

foreach (var appointment in protectedAppointments)
{
    var appointmentDate = DateOnly.FromDateTime(
        appointment.StartTime);

    bool isCovered = input.Days.Any(day =>
        day.Day == appointmentDate.DayOfWeek &&
        !day.IsClosed &&
        appointment.StartTime >=
            appointmentDate.ToDateTime(day.OpeningTime) &&
        appointment.EndTime <=
            appointmentDate.ToDateTime(day.ClosingTime));

    if (!isCovered)
    {
        ModelState.AddModelError(
            string.Empty,
            $"#{appointment.Id} numaralı randevu " +
            "yeni klinik çalışma saatlerine uygun değil. " +
            $"Randevu tarihi: " +
            $"{appointment.StartTime:dd.MM.yyyy HH:mm}.");

        return View("Index", input);
    }
}

        foreach (var day in input.Days)
        {
            var workingHour = clinic.WorkingHours
                .FirstOrDefault(x => x.DayOfWeek == day.Day);

            if (workingHour == null)
            {
                workingHour = new ClinicWorkingHour
                {
                    ClinicId = clinic.Id,
                    DayOfWeek = day.Day
                };

                clinic.WorkingHours.Add(workingHour);
            }

            workingHour.OpeningTime = day.OpeningTime;
            workingHour.ClosingTime = day.ClosingTime;
            workingHour.IsClosed = day.IsClosed;
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] =
            "Klinik çalışma saatleri başarıyla kaydedildi.";

        return RedirectToAction(nameof(Index));
    }
}