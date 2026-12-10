using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class SpecialtiesController : Controller
{
    private readonly ApplicationDbContext _context;

    public SpecialtiesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Uzmanlik alanlarini listele
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var specialties = await _context.Specialties
            .AsNoTracking()
            .Include(x => x.VeterinarianSpecialties)
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View(specialties);
    }

    // Ekleme veya duzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return View("Form", new SpecialtyFormViewModel());
        }

        var specialty = await _context.Specialties
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (specialty == null)
        {
            return NotFound();
        }

        var model = new SpecialtyFormViewModel
        {
            Id = specialty.Id,
            Name = specialty.Name,
            Description = specialty.Description
        };

        return View("Form", model);
    }

    // Uzmanlik alani olustur veya guncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        [FromRoute] int? id,
        SpecialtyFormViewModel input)
    {
        input.Id = id;

        if (!ModelState.IsValid)
        {
            return View("Form", input);
        }

        Specialty? specialty = null;

        if (id.HasValue)
        {
            specialty = await _context.Specialties
                .FindAsync(id.Value);

            if (specialty == null)
            {
                return NotFound();
            }
        }

        var name = input.Name.Trim();

        // Ayni isimde uzmanlik olmasini engelle
        var existingNames = await _context.Specialties
            .Where(x => !id.HasValue || x.Id != id.Value)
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
                "Bu uzmanlık alanı zaten bulunmaktadır.");

            return View("Form", input);
        }

        bool isNew = specialty == null;

        if (specialty == null)
        {
            specialty = new Specialty();
            _context.Specialties.Add(specialty);
        }

        specialty.Name = name;
        specialty.Description = input.Description?.Trim();

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Uzmanlık alanı kaydedilemedi.");

            return View("Form", input);
        }

        TempData["SuccessMessage"] = isNew
            ? "Uzmanlık alanı başarıyla oluşturuldu."
            : "Uzmanlık alanı başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    // Uzmanlik alanini sil
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var specialty = await _context.Specialties
            .FindAsync(id);

        if (specialty == null)
        {
            return NotFound();
        }

        bool isAssigned =
            await _context.VeterinarianSpecialties
                .AnyAsync(x => x.SpecialtyId == id);

        if (isAssigned)
        {
            TempData["ErrorMessage"] =
                "Bu uzmanlık alanı veterinerlere atanmıştır. " +
                "Silmeden önce ilgili atamaları kaldırınız.";

            return RedirectToAction(nameof(Index));
        }

        _context.Specialties.Remove(specialty);

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Uzmanlık alanı başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "Uzmanlık alanı silinemedi.";
        }

        return RedirectToAction(nameof(Index));
    }
}