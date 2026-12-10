using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class ClinicsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClinicsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Klinik bilgilerini goruntuleme
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var clinic = await _context.Clinics
            .AsNoTracking()
            .SingleOrDefaultAsync();

        return View(clinic ?? new Clinic());
    }

    // Klinik bilgilerini olusturma veya guncelleme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        [Bind("Name,Address,Phone,Email,Description")]
        Clinic input)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", input);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var clinic = await _context.Clinics
            .SingleOrDefaultAsync();

        bool isNew = clinic == null;

        if (clinic == null)
        {
            clinic = new Clinic();
            _context.Clinics.Add(clinic);
        }

        clinic.Name = input.Name.Trim();
        clinic.Address = input.Address.Trim();
        clinic.Phone = input.Phone?.Trim();
        clinic.Email = input.Email?.Trim();
        clinic.Description = input.Description?.Trim();

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] = isNew
            ? "Klinik bilgileri başarıyla oluşturuldu."
            : "Klinik bilgileri başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }
}