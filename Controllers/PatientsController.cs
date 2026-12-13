using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = RoleNames.Veteriner)]
public class PatientsController : Controller
{
    private readonly VaccinationService _vaccinationService;
    private readonly AppointmentService _appointmentService;

    public PatientsController(
        VaccinationService vaccinationService,
        AppointmentService appointmentService)
    {
        _vaccinationService = vaccinationService;
        _appointmentService = appointmentService;
    }

    // Veterinerin hastalarini listele
[HttpGet]
public async Task<IActionResult> Index(string? search)
{
    var patients = await _vaccinationService
        .GetAccessiblePets(User)
        .AsNoTracking()
        .OrderBy(p => p.Name)
        .ToListAsync();

    // Buyuk ve kucuk harf duyarliligi olmadan arama
    if (!string.IsNullOrWhiteSpace(search))
    {
        var term = search.Trim();

        var compareInfo = CultureInfo
            .GetCultureInfo("tr-TR").CompareInfo;

        bool Matches(string value)
        {
            return value.Contains(
                term,
                StringComparison.OrdinalIgnoreCase)
                ||
                compareInfo.IndexOf(
                    value,
                    term,
                    CompareOptions.IgnoreCase) >= 0;
        }

        patients = patients.Where(p =>
            Matches(p.Name) ||
            Matches(p.Species) ||
            Matches(p.Breed))
            .ToList();
    }

    ViewData["Search"] = search;

    return View(patients);
}

    // Hasta detaylarini goster
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _vaccinationService
            .GetAccessiblePets(User)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet == null)
        {
            return NotFound();
        }

        // Sadece ilgili veterinerin bu hastaya ait randevulari
        var appointments = await _appointmentService
            .GetManagedAppointments(User)
            .AsNoTracking()
            .Where(a => a.PetId == id)
            .Include(a => a.Service)
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();

        var model = new PatientDetailsViewModel
        {
            Pet = pet,

            Appointments = appointments
        };

        return View(model);
    }
}