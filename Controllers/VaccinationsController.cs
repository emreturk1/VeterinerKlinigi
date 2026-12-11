using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles =
    RoleNames.Admin + "," +
    RoleNames.Veteriner + "," +
    RoleNames.Uye)]
public class VaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly VaccinationService _vaccinationService;

    public VaccinationsController(
        ApplicationDbContext context,
        VaccinationService vaccinationService)
    {
        _context = context;
        _vaccinationService = vaccinationService;
    }

    // Asi kayitlarini listele
    [HttpGet]
    public async Task<IActionResult> Index(int? petId)
    {
        var query = _vaccinationService
            .GetAccessiblePets(User)
            .AsNoTracking();

        if (petId.HasValue)
        {
            query = query.Where(p => p.Id == petId.Value);
        }

        var pets = await query
            .Include(p => p.Vaccinations)
            .OrderBy(p => p.Name)
            .ToListAsync();

        if (petId.HasValue && pets.Count == 0)
        {
            return NotFound();
        }

        return View(pets);
    }

    // Asi ekleme veya duzenleme formu
    [HttpGet]
    [Authorize(Roles =
        RoleNames.Admin + "," + RoleNames.Veteriner)]
    public async Task<IActionResult> Edit(
        [FromQuery] int petId,
        int? id)
    {
        var pet = await _vaccinationService
            .GetAccessiblePets(User, forWrite: true)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet == null)
        {
            return NotFound();
        }

        var model = new VaccinationFormViewModel
        {
            PetId = pet.Id,
            PetName = pet.Name
        };

        if (id.HasValue)
        {
            var vaccination = await _vaccinationService
                .GetAccessibleVaccinations(
                    User, forWrite: true)
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.Id == id.Value &&
                    v.PetId == petId);

            if (vaccination == null)
            {
                return NotFound();
            }

            model.Id = vaccination.Id;
            model.VaccineName = vaccination.VaccineName;
            model.VaccinationDate = vaccination.VaccinationDate;
            model.NextDoseDate = vaccination.NextDoseDate;
            model.Notes = vaccination.Notes;
        }

        return View("Form", model);
    }

    // Asi kaydi olustur veya guncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles =
        RoleNames.Admin + "," + RoleNames.Veteriner)]
    public async Task<IActionResult> Save(
        [FromQuery] int petId,
        [FromRoute] int? id,
        VaccinationFormViewModel input)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var pet = await _vaccinationService
            .GetAccessiblePets(User, forWrite: true)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet == null)
        {
            return NotFound();
        }

        input.Id = id;
        input.PetId = pet.Id;
        input.PetName = pet.Name;

        Vaccination? vaccination = null;

        if (id.HasValue)
        {
            vaccination = await _vaccinationService
                .GetAccessibleVaccinations(
                    User, forWrite: true)
                .FirstOrDefaultAsync(v =>
                    v.Id == id.Value &&
                    v.PetId == petId);

            if (vaccination == null)
            {
                return NotFound();
            }
        }

        if (!ModelState.IsValid)
        {
            return View("Form", input);
        }

        var today =
            DateOnly.FromDateTime(DateTime.Today);

        var dateError =
            VaccinationService.ValidateDates(
                input.VaccinationDate!.Value,
                input.NextDoseDate,
                today);

        if (dateError != null)
        {
            ModelState.AddModelError(
                string.Empty,
                dateError);

            return View("Form", input);
        }

        bool isNew = vaccination == null;

        if (vaccination == null)
        {
            vaccination = new Vaccination
            {
                PetId = pet.Id
            };

            _context.Vaccinations.Add(vaccination);
        }

        vaccination.VaccineName =
            input.VaccineName.Trim();

        vaccination.VaccinationDate =
            input.VaccinationDate.Value;

        vaccination.NextDoseDate =
            input.NextDoseDate;

        vaccination.Notes =
            input.Notes?.Trim();

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] = isNew
                ? "Aşı kaydı başarıyla oluşturuldu."
                : "Aşı kaydı başarıyla güncellendi.";
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Aşı kaydı kaydedilemedi.");

            return View("Form", input);
        }

        return RedirectToAction(
            nameof(Index),
            new { petId });
    }

    // Asi kaydi sil
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles =
        RoleNames.Admin + "," + RoleNames.Veteriner)]
    public async Task<IActionResult> Delete(
        [FromRoute] int id,
        [FromQuery] int petId)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var vaccination = await _vaccinationService
            .GetAccessibleVaccinations(
                User, forWrite: true)
            .FirstOrDefaultAsync(v =>
                v.Id == id &&
                v.PetId == petId);

        if (vaccination == null)
        {
            return NotFound();
        }

        _context.Vaccinations.Remove(vaccination);

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Aşı kaydı başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "Aşı kaydı silinemedi.";
        }

        return RedirectToAction(
            nameof(Index),
            new { petId });
    }
}