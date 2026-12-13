using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize]
public class PanelController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (User.IsInRole(RoleNames.Admin))
        {
            return RedirectToAction(nameof(Admin));
        }

        if (User.IsInRole(RoleNames.Veteriner))
        {
            return RedirectToAction(nameof(Veteriner));
        }

        if (User.IsInRole(RoleNames.Uye))
        {
            return RedirectToAction(nameof(Uye));
        }

        return Forbid();
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public IActionResult Admin()
    {
        return View();
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Veteriner)]
public async Task<IActionResult> Veteriner(
    [FromServices] AppointmentService appointmentService,
    [FromServices] VaccinationService vaccinationService)
{
    var now = AppointmentRules.GetClinicNow();

    var todayStart = now.Date;
    var todayEnd = todayStart.AddDays(1);

    // Veterinerin kendi randevularini getir
    var appointments = appointmentService
        .GetManagedAppointments(User)
        .AsNoTracking();

    // Veterinerin erisebildigi hastalari getir
    var patients = vaccinationService
        .GetAccessiblePets(User)
        .AsNoTracking();

    // Bugunku randevulari getir
    var todayAppointments = await appointments
        .Where(a =>
            a.StartTime >= todayStart &&
            a.StartTime < todayEnd)
        .Include(a => a.Pet)
        .Include(a => a.Service)
        .OrderBy(a => a.StartTime)
        .ToListAsync();

    var model = new VeterinarianDashboardViewModel
    {
        TotalPatients = await patients.CountAsync(),

        TodayAppointmentsCount = todayAppointments.Count,

        PendingAppointments = await appointments
            .CountAsync(a =>
                a.Status == AppointmentStatus.Pending),

        ApprovedAppointments = await appointments
            .CountAsync(a =>
                a.Status == AppointmentStatus.Approved),

        CompletedAppointments = await appointments
            .CountAsync(a =>
                a.Status == AppointmentStatus.Completed),

        TodayAppointments = todayAppointments
    };

    return View(model);
}

    [HttpGet]
    [Authorize(Roles = RoleNames.Uye)]
    public IActionResult Uye()
    {
        return View();
    }
}