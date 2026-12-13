using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = RoleNames.Uye)]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly AppointmentService _appointmentService;

    public AppointmentsController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        AppointmentService appointmentService)
    {
        _context = context;
        _userManager = userManager;
        _appointmentService = appointmentService;
    }

    // Kullanicinin kendi randevularini getir
    private IQueryable<Appointment> OwnedAppointments()
    {
        var userId = _userManager.GetUserId(User);

        return _context.Appointments
            .Where(a =>
                userId != null &&
                a.Pet!.OwnerId == userId);
    }

    // Hayvan ve hizmet seceneklerini yukle
    private async Task LoadOptionsAsync(
        AppointmentFormViewModel model)
    {
        var userId = _userManager.GetUserId(User);

        var pets = await _context.Pets
            .AsNoTracking()
            .Where(p =>
                userId != null &&
                p.OwnerId == userId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        model.PetOptions = pets
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} - {p.Breed}"
            })
            .ToList();

        var services = await _context.Services
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();

        model.ServiceOptions = services
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),

                Text = s.Name +
                       $" ({s.DurationMinutes} dk - " +
                       s.Price.ToString(
                           "N2",
                           CultureInfo.GetCultureInfo("tr-TR")) +
                       " TL)"
            })
            .ToList();
    }

    // Kullanicinin randevularini listele
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var appointments = await OwnedAppointments()
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();

        return View(appointments);
    }

    // Uyenin tamamlanmis muayenelerini getir
[HttpGet]
public async Task<IActionResult> ExaminationHistory(
    int? petId)
{
    var userId = _userManager.GetUserId(User);

    if (userId == null)
    {
        return Forbid();
    }

    var pets = await _context.Pets
        .AsNoTracking()
        .Where(p => p.OwnerId == userId)
        .OrderBy(p => p.Name)
        .ToListAsync();

    // Secilen hayvanin kullaniciya ait oldugunu kontrol et
    if (petId.HasValue &&
        !pets.Any(p => p.Id == petId.Value))
    {
        return NotFound();
    }

    var query = OwnedAppointments()
        .AsNoTracking()
        .Where(a =>
            a.Status == AppointmentStatus.Completed);

    // Hayvana gore filtreleme
    if (petId.HasValue)
    {
        query = query.Where(a =>
            a.PetId == petId.Value);
    }

    var examinations = await query
        .Include(a => a.Pet)
        .Include(a => a.Service)
        .Include(a => a.Veterinarian)
        .OrderByDescending(a => a.StartTime)
        .ToListAsync();

    ViewBag.Pets = new SelectList(
        pets,
        "Id",
        "Name",
        petId);

    ViewBag.SelectedPetId = petId;

    return View(examinations);
}

    // Yeni randevu formunu ac
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new AppointmentFormViewModel
        {
            Date = DateOnly.FromDateTime(
                AppointmentRules.GetClinicNow())
        };

        await LoadOptionsAsync(model);

        return View("Form", model);
    }

    // Randevu detaylarini goster
[HttpGet]
public async Task<IActionResult> Details(int id)
{
    var appointment = await OwnedAppointments()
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

// Randevu duzenleme formunu ac
[HttpGet]
public async Task<IActionResult> Edit(int id)
{
    var appointment = await OwnedAppointments()
        .AsNoTracking()
        .FirstOrDefaultAsync(a => a.Id == id);

    if (appointment == null)
    {
        return NotFound();
    }

    if (!AppointmentService.CanEdit(
        appointment,
        AppointmentRules.GetClinicNow()))
    {
        TempData["ErrorMessage"] =
            "Bu randevu artık düzenlenemez.";

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    var model = new AppointmentFormViewModel
    {
        Id = appointment.Id,
        PetId = appointment.PetId,
        ServiceId = appointment.ServiceId,
        VeterinarianId = appointment.VeterinarianId,

        Date = DateOnly.FromDateTime(
            appointment.StartTime),

        StartTime = TimeOnly.FromDateTime(
            appointment.StartTime),

        OwnerNote = appointment.OwnerNote
    };

    await LoadOptionsAsync(model);

    return View("Form", model);
}

    // Secilen hizmete uygun veterinerleri getir
    [HttpGet]
    public async Task<IActionResult> GetVeterinarians(
        int serviceId)
    {
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == serviceId &&
                s.IsActive);

        if (service == null)
        {
            return NotFound(new
            {
                message = "Hizmet bulunamadı."
            });
        }

        var veterinarians = await _context.Veterinarians
            .AsNoTracking()
            .Where(v =>
                v.IsActive &&
                v.ClinicId == service.ClinicId &&
                v.VeterinarianServices.Any(s =>
                    s.ServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .Select(v => new
            {
                id = v.Id,
                name = v.FullName
            })
            .ToListAsync();

        return Json(new
        {
            durationMinutes = service.DurationMinutes,
            price = service.Price,
            veterinarians
        });
    }

    // Uygun randevu saatlerini getir
    [HttpGet]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetAvailableSlots(
    int petId,
    int serviceId,
    int veterinarianId,
    DateOnly? date,
    int? excludeAppointmentId)
    {
        if (!ModelState.IsValid ||
            petId <= 0 ||
            serviceId <= 0 ||
            veterinarianId <= 0 ||
            !date.HasValue)
        {
            return BadRequest(new
            {
                message = "Randevu bilgileri eksik veya geçersiz."
            });
        }

        var result = await _appointmentService
    .GetAvailableSlotsAsync(
        User,
        petId,
        serviceId,
        veterinarianId,
        date.Value,
        excludeAppointmentId);

        if (result.Error != null)
        {
            return BadRequest(new
            {
                message = result.Error
            });
        }

        var slots = result.Slots
            .Select(s => s.ToString("HH:mm"))
            .ToList();

        return Json(new { slots });
    }

    // Randevuyu kaydet
    [HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Save(
    [FromRoute] int? id,
    AppointmentFormViewModel input)
{
    input.Id = id;

    if (id.HasValue)
    {
        var appointment = await OwnedAppointments()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id.Value);

        if (appointment == null)
        {
            return NotFound();
        }

        if (!AppointmentService.CanEdit(
            appointment,
            AppointmentRules.GetClinicNow()))
        {
            TempData["ErrorMessage"] =
                "Bu randevu artık düzenlenemez.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }
    }

    if (!ModelState.IsValid)
    {
        await LoadOptionsAsync(input);

        return View("Form", input);
    }

    (int? AppointmentId, string? Error) result;

    // ID varsa mevcut randevuyu guncelle
    if (id.HasValue)
    {
        result = await _appointmentService.UpdateAsync(
            User,
            id.Value,
            input.PetId!.Value,
            input.ServiceId!.Value,
            input.VeterinarianId!.Value,
            input.Date!.Value,
            input.StartTime!.Value,
            input.OwnerNote);
    }
    else
    {
        // ID yoksa yeni randevu olustur
        result = await _appointmentService.CreateAsync(
            User,
            input.PetId!.Value,
            input.ServiceId!.Value,
            input.VeterinarianId!.Value,
            input.Date!.Value,
            input.StartTime!.Value,
            input.OwnerNote);
    }

    if (result.AppointmentId == null)
    {
        ModelState.AddModelError(
            string.Empty,
            result.Error ?? "Randevu kaydedilemedi.");

        await LoadOptionsAsync(input);

        return View("Form", input);
    }

    TempData["SuccessMessage"] = id.HasValue
        ? "Randevunuz başarıyla güncellendi."
        : "Randevunuz başarıyla oluşturuldu. Onay bekleniyor.";

        return RedirectToAction(nameof(Index));
    }

    // Randevuyu iptal et
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Cancel([FromRoute] int id)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync();

    var appointment = await OwnedAppointments()
        .FirstOrDefaultAsync(a => a.Id == id);

    if (appointment == null)
    {
        return NotFound();
    }

    if (!AppointmentService.CanCancel(
        appointment,
        AppointmentRules.GetClinicNow()))
    {
        TempData["ErrorMessage"] =
            "Bu randevu iptal edilemez.";

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    appointment.Status = AppointmentStatus.Cancelled;

    try
    {
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] =
            "Randevunuz başarıyla iptal edildi.";
    }
    catch (DbUpdateException)
    {
        TempData["ErrorMessage"] =
            "Randevu iptal edilemedi.";
    }

    return RedirectToAction(
        nameof(Details),
        new { id });
}

// Iptal edilen veya reddedilen randevuyu sil
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Delete([FromRoute] int id)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync();

    var appointment = await OwnedAppointments()
        .FirstOrDefaultAsync(a => a.Id == id);

    if (appointment == null)
    {
        return NotFound();
    }

    if (!AppointmentService.CanDelete(appointment))
    {
        TempData["ErrorMessage"] =
            "Yalnızca iptal edilen veya reddedilen " +
            "randevular silinebilir.";

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    _context.Appointments.Remove(appointment);

    try
    {
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] =
            "Randevu başarıyla silindi.";
    }
    catch (DbUpdateException)
    {
        TempData["ErrorMessage"] =
            "Randevu silinemedi.";
    }

    return RedirectToAction(nameof(Index));
}

}