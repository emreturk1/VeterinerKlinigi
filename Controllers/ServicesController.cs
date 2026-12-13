using System.Globalization;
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
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Klinik kimligini getir
    private async Task<int?> GetClinicIdAsync()
    {
        return await _context.Clinics
            .Select(x => (int?)x.Id)
            .SingleOrDefaultAsync();
    }

    // Hizmetleri listele
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var clinicId = await GetClinicIdAsync();

        if (clinicId == null)
        {
            return RedirectToAction("Index", "Clinics");
        }

        var services = await _context.Services
            .AsNoTracking()
            .Where(x => x.ClinicId == clinicId.Value)
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View(services);
    }

    // Hizmet detaylarini goster
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var clinicId = await GetClinicIdAsync();

        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == id && x.ClinicId == clinicId);

        if (service == null)
        {
            return NotFound();
        }

        return View(service);
    }

    // Hizmet ekleme veya duzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        var clinicId = await GetClinicIdAsync();

        if (clinicId == null)
        {
            return RedirectToAction("Index", "Clinics");
        }

        // Id yoksa yeni hizmet formu
        if (id == null)
        {
            return View("Form", new ServiceFormViewModel());
        }

        // Id varsa mevcut hizmeti getir
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == id && x.ClinicId == clinicId);

        if (service == null)
        {
            return NotFound();
        }

        var model = new ServiceFormViewModel
        {
            Id = service.Id,
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,

            Price = service.Price.ToString(
                "0.00", CultureInfo.InvariantCulture),

            IsActive = service.IsActive
        };

        return View("Form", model);
    }

    // Hizmeti kaydet veya guncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        [FromRoute] int? id,
        ServiceFormViewModel input)
    {
        input.Id = id;

        await using var transaction =
        await _context.Database.BeginTransactionAsync();

        var clinicId = await GetClinicIdAsync();

        if (clinicId == null)
        {
            return RedirectToAction("Index", "Clinics");
        }

        Service? service = null;

        if (id.HasValue)
        {
            service = await _context.Services
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    x.ClinicId == clinicId);

            if (service == null)
            {
                return NotFound();
            }
        }

        if (!ModelState.IsValid)
        {
            return View("Form", input);
        }

        // Virgullu ve noktali fiyat girisini destekle
        var priceText = input.Price.Trim()
            .Replace(',', '.');

        bool validPrice = decimal.TryParse(
            priceText,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out decimal price);

        if (!validPrice ||
            price < 0 ||
            price > 1000000)
        {
            ModelState.AddModelError(
                nameof(input.Price),
                "Geçerli bir hizmet ücreti giriniz.");

            return View("Form", input);
        }

        var name = input.Name.Trim();

        // Ayni isimli hizmetleri engelle
        var existingNames = await _context.Services
            .Where(x => x.ClinicId == clinicId &&
                        (!id.HasValue || x.Id != id.Value))
            .Select(x => x.Name)
            .ToListAsync();

        if (existingNames.Any(x =>
            string.Equals(
                x,
                name,
                StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(
                nameof(input.Name),
                "Bu isimde bir hizmet zaten bulunmaktadır.");

            return View("Form", input);
        }

        bool isNew = service == null;

        if (service == null)
        {
            service = new Service
            {
                ClinicId = clinicId.Value
            };

            _context.Services.Add(service);
        }

        service.Name = name;
        service.Description = input.Description?.Trim();
        service.DurationMinutes = input.DurationMinutes;
        service.Price = price;

        // Mevcut randevusu olan hizmeti pasif yapmayi engelle
if (!input.IsActive && service.Id > 0)
{
    bool hasProtectedAppointments =
        await AppointmentProtection
            .GetProtectedAppointments(_context)
            .AnyAsync(a => a.ServiceId == service.Id);

    if (hasProtectedAppointments)
    {
        ModelState.AddModelError(
            nameof(input.IsActive),
            "Bu hizmete ait bekleyen veya onaylanmış " +
            "randevular bulunmaktadır. " +
            "Hizmet pasif hale getirilemez.");

        return View("Form", input);
    }
}

        service.IsActive = input.IsActive;

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Hizmet kaydedilemedi. Lütfen bilgileri kontrol ediniz.");

            return View("Form", input);
        }

        TempData["SuccessMessage"] = isNew
            ? "Hizmet başarıyla oluşturuldu."
            : "Hizmet başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // Hizmeti sil
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var clinicId = await GetClinicIdAsync();

        var service = await _context.Services
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.ClinicId == clinicId);

        if (service == null)
        {
            return NotFound();
        }

        bool hasAppointments = await _context.Appointments
            .AnyAsync(x => x.ServiceId == id);

        if (hasAppointments)
        {
            TempData["ErrorMessage"] =
                "Bu hizmete ait randevular bulunmaktadır. " +
                "Hizmeti silmek yerine pasif hale getirebilirsiniz.";

            return RedirectToAction(nameof(Index));
        }
        bool isAssigned = await _context.VeterinarianServices
    .AnyAsync(x => x.ServiceId == id);

if (isAssigned)
{
    TempData["ErrorMessage"] =
        "Bu hizmet veterinerlere atanmıştır. " +
        "Silmeden önce ilgili hizmet atamalarını kaldırınız.";

    return RedirectToAction(nameof(Index));
}
        _context.Services.Remove(service);

        try
        {
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Hizmet başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "Hizmet ilişkili kayıtlar nedeniyle silinemedi.";
        }

        return RedirectToAction(nameof(Index));
    }
}