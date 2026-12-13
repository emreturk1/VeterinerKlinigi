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
public class VeterinarianAvailabilitiesController : Controller
{
    private readonly ApplicationDbContext _context;

    public VeterinarianAvailabilitiesController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // Veterineri ve musaitliklerini getir
    private async Task<Veterinarian?> GetVeterinarianAsync(int id)
    {
        var clinicId = await _context.Clinics
            .Select(x => (int?)x.Id)
            .SingleOrDefaultAsync();

        return await _context.Veterinarians
            .AsNoTracking()
            .Include(x => x.Availabilities)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.ClinicId == clinicId);
    }

    // Musaitlikleri listele
    [HttpGet]
    public async Task<IActionResult> Index(int veterinarianId)
    {
        var veterinarian =
            await GetVeterinarianAsync(veterinarianId);

        if (veterinarian == null)
        {
            return NotFound();
        }

        return View(veterinarian);
    }

    // Ekleme veya duzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(
        int veterinarianId,
        int? editId)
    {
        var veterinarian =
            await GetVeterinarianAsync(veterinarianId);

        if (veterinarian == null)
        {
            return NotFound();
        }

        var model = new AvailabilityFormViewModel
        {
            VeterinarianId = veterinarian.Id,
            VeterinarianName = veterinarian.FullName
        };

        if (editId.HasValue)
        {
            var availability = veterinarian.Availabilities
                .FirstOrDefault(x => x.Id == editId.Value);

            if (availability == null)
            {
                return NotFound();
            }

            model.Id = availability.Id;
            model.Day = availability.DayOfWeek;
            model.StartTime = availability.StartTime;
            model.EndTime = availability.EndTime;
            model.IsActive = availability.IsActive;
        }

        return View("Form", model);
    }

    // Musaitlik olustur veya guncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        [FromQuery] int veterinarianId,
        [FromQuery] int? editId,
        AvailabilityFormViewModel input)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var veterinarian =
            await GetVeterinarianAsync(veterinarianId);

        if (veterinarian == null)
        {
            return NotFound();
        }

        input.Id = editId;
        input.VeterinarianId = veterinarian.Id;
        input.VeterinarianName = veterinarian.FullName;

        VeterinarianAvailability? availability = null;

        if (editId.HasValue)
        {
            availability =
                await _context.VeterinarianAvailabilities
                    .FirstOrDefaultAsync(x =>
                        x.Id == editId.Value &&
                        x.VeterinarianId == veterinarianId);

            if (availability == null)
            {
                return NotFound();
            }
        }

        if (!ModelState.IsValid)
        {
            return View("Form", input);
        }

        var day = input.Day!.Value;
        var start = input.StartTime!.Value;
        var end = input.EndTime!.Value;

        // Baslangic ve bitis saatlerini kontrol et
        if (end <= start)
        {
            ModelState.AddModelError(
                nameof(input.EndTime),
                "Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        // Ayni zaman araligini tekrar eklemeyi engelle
        bool isDuplicate = veterinarian.Availabilities
            .Any(x =>
                x.Id != editId &&
                x.DayOfWeek == day &&
                x.StartTime == start &&
                x.EndTime == end);

        if (isDuplicate)
        {
            ModelState.AddModelError(
                string.Empty,
                "Bu zaman aralığı zaten kayıtlıdır.");
        }

        // Aktif musaitlikler icin klinik saatlerini kontrol et
        if (input.IsActive)
        {
            var workingHour = await _context.ClinicWorkingHours
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.ClinicId == veterinarian.ClinicId &&
                    x.DayOfWeek == day);

            if (workingHour == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Bu gün için klinik çalışma saatleri tanımlanmamış.");
            }
            else if (workingHour.IsClosed)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Klinik seçilen günde kapalıdır.");
            }
            else if (!AvailabilityRules.IsWithinWorkingHours(
                start,
                end,
                workingHour.OpeningTime,
                workingHour.ClosingTime))
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Müsaitlik saatleri klinik çalışma saatleri " +
                    $"({workingHour.OpeningTime:HH:mm} - " +
                    $"{workingHour.ClosingTime:HH:mm}) " +
                    "arasında olmalıdır.");
            }

            // Mevcut aktif musaitliklerle cakisma kontrolu
            bool hasOverlap = veterinarian.Availabilities
                .Any(x =>
                    x.Id != editId &&
                    x.DayOfWeek == day &&
                    x.IsActive &&
                    AvailabilityRules.Overlaps(
                        start,
                        end,
                        x.StartTime,
                        x.EndTime));

            if (hasOverlap)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Bu saat aralığı mevcut bir müsaitlik ile çakışıyor.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View("Form", input);
        }

        // Degisiklik sonrasinda olusacak musaitlikleri hazirla
var proposedAvailabilities = veterinarian.Availabilities
    .Where(a => a.Id != editId)
    .ToList();

proposedAvailabilities.Add(
    new VeterinarianAvailability
    {
        VeterinarianId = veterinarianId,
        DayOfWeek = day,
        StartTime = start,
        EndTime = end,
        IsActive = input.IsActive
    });

// Korunmasi gereken randevulari getir
var protectedAppointments =
    await AppointmentProtection
        .GetProtectedAppointments(_context)
        .AsNoTracking()
        .Where(a => a.VeterinarianId == veterinarianId)
        .ToListAsync();

// Yeni musaitliklerin mevcut randevulara etkisini kontrol et
var affectedAppointment = protectedAppointments
    .FirstOrDefault(a =>
        !AppointmentProtection.IsCoveredByAvailability(
            a,
            proposedAvailabilities));

if (affectedAppointment != null)
{
    ModelState.AddModelError(
        string.Empty,
        $"Bu değişiklik #{affectedAppointment.Id} numaralı " +
        $"randevuyu etkiliyor. " +
        $"Randevu tarihi: " +
        $"{affectedAppointment.StartTime:dd.MM.yyyy HH:mm}. " +
        "Müsaitlik değiştirilemez.");

    return View("Form", input);
}

        bool isNew = availability == null;

        if (availability == null)
        {
            availability = new VeterinarianAvailability
            {
                VeterinarianId = veterinarianId
            };

            _context.VeterinarianAvailabilities.Add(availability);
        }

        availability.DayOfWeek = day;
        availability.StartTime = start;
        availability.EndTime = end;
        availability.IsActive = input.IsActive;

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] = isNew
                ? "Müsaitlik başarıyla oluşturuldu."
                : "Müsaitlik başarıyla güncellendi.";
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Müsaitlik kaydedilemedi.");

            return View("Form", input);
        }

        return RedirectToAction(
            nameof(Index),
            new { veterinarianId });
    }

    // Musaitlik kaydini sil
    // Musaitlik kaydini sil
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Delete(
    [FromRoute] int id,
    [FromQuery] int veterinarianId)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync();

    var veterinarian =
        await GetVeterinarianAsync(veterinarianId);

    if (veterinarian == null)
    {
        return NotFound();
    }

    var availability =
        await _context.VeterinarianAvailabilities
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.VeterinarianId == veterinarianId);

    if (availability == null)
    {
        return NotFound();
    }

    // Silinecek kayit haric kalan musaitlikleri getir
    var remainingAvailabilities = veterinarian.Availabilities
        .Where(a => a.Id != id)
        .ToList();

    // Mevcut randevulari kontrol et
    var protectedAppointments =
        await AppointmentProtection
            .GetProtectedAppointments(_context)
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .ToListAsync();

    var affectedAppointment = protectedAppointments
        .FirstOrDefault(a =>
            !AppointmentProtection.IsCoveredByAvailability(
                a,
                remainingAvailabilities));

    if (affectedAppointment != null)
    {
        TempData["ErrorMessage"] =
            $"Bu müsaitlik silinirse " +
            $"#{affectedAppointment.Id} numaralı " +
            "randevu etkilenir. Silme işlemi engellendi.";

        return RedirectToAction(
            nameof(Index),
            new { veterinarianId });
    }

    _context.VeterinarianAvailabilities.Remove(availability);

    try
    {
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] =
            "Müsaitlik başarıyla silindi.";
    }
    catch (DbUpdateException)
    {
        TempData["ErrorMessage"] =
            "Müsaitlik silinemedi.";
    }

    return RedirectToAction(
        nameof(Index),
        new { veterinarianId });
}
}