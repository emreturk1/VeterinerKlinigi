using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles =
    RoleNames.Admin + "," + RoleNames.Veteriner)]
public class AppointmentManagementController : Controller
{
    private readonly AppointmentService _appointmentService;

    public AppointmentManagementController(
        AppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    // Yetki kapsamindaki randevulari listele
    [HttpGet]
    public async Task<IActionResult> Index(
        AppointmentStatus? status)
    {
        var query = _appointmentService
            .GetManagedAppointments(User)
            .AsNoTracking();

        if (!ModelState.IsValid ||
            (status.HasValue &&
             !Enum.IsDefined(status.Value)))
        {
            return BadRequest();
        }

        if (status.HasValue)
        {
            query = query.Where(a =>
                a.Status == status.Value);
        }

        var appointments = await query
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .OrderBy(a =>
                a.Status == AppointmentStatus.Pending ? 0 : 1)
            .ThenBy(a => a.StartTime)
            .ToListAsync();

        ViewData["SelectedStatus"] = status;

        return View(appointments);
    }

    // Randevu detaylarini getir
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService
            .GetManagedAppointments(User)
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        return View(appointment);
    }

    // Randevuyu onayla
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(
        [FromRoute] int id)
    {
        var result = await _appointmentService
            .DecideAsync(
                User,
                id,
                approve: true);

        if (!result.Found)
        {
            return NotFound();
        }

        if (result.Error != null)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] =
                "Randevu başarıyla onaylandı.";
        }

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    // Muayene notunu kaydet
[HttpPost]
[ValidateAntiForgeryToken]
[Authorize(Roles = RoleNames.Veteriner)]
public async Task<IActionResult> SaveExamination(
    [FromRoute] int id,
    string? examinationNote)
{
    var result = await _appointmentService
        .SaveExaminationAsync(
            User,
            id,
            examinationNote);

    if (!result.Found)
    {
        return NotFound();
    }

    if (result.Error != null)
    {
        TempData["ErrorMessage"] = result.Error;
    }
    else
    {
        TempData["SuccessMessage"] =
            "Muayene notu başarıyla kaydedildi. " +
            "Randevu tamamlandı.";
    }

    return RedirectToAction(
        nameof(Details),
        new { id });
}

    // Randevuyu reddet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(
        [FromRoute] int id,
        string? rejectionReason)
    {
        var result = await _appointmentService
            .DecideAsync(
                User,
                id,
                approve: false,
                rejectionReason: rejectionReason);

        if (!result.Found)
        {
            return NotFound();
        }

        if (result.Error != null)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] =
                "Randevu başarıyla reddedildi.";
        }

        return RedirectToAction(
            nameof(Details),
            new { id });
    }
}