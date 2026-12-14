using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize(Roles = RoleNames.Uye)]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public class AppointmentsApiController : ControllerBase
{
    private readonly AppointmentService _appointmentService;
    private readonly VaccinationService _vaccinationService;

    public AppointmentsApiController(
        AppointmentService appointmentService,
        VaccinationService vaccinationService)
    {
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
    }

    // Entity verilerini DTO nesnelerine donustur
    private static IQueryable<AppointmentDto> ToDto(
        IQueryable<Appointment> query)
    {
        return query.Select(a => new AppointmentDto
        {
            Id = a.Id,

            PetId = a.PetId,
            PetName = a.Pet!.Name,

            VeterinarianId = a.VeterinarianId,
            VeterinarianName = a.Veterinarian!.FullName,

            ServiceId = a.ServiceId,
            ServiceName = a.Service!.Name,

            StartTime = a.StartTime,
            EndTime = a.EndTime,

            DurationMinutes = a.DurationMinutes,
            Price = a.Price,

            Status = (int)a.Status,

            OwnerNote = a.OwnerNote,

            ExaminationNote = a.ExaminationNote,

            RejectionReason = a.RejectionReason
        });
    }

    // Guvenli POST islemleri icin antiforgery token olustur
[HttpGet("csrf-token")]
public IActionResult GetCsrfToken(
    [FromServices] IAntiforgery antiforgery)
{
    var tokens = antiforgery.GetAndStoreTokens(HttpContext);

    return Ok(new
    {
        token = tokens.RequestToken,
        headerName = tokens.HeaderName
    });
}

    // Uyenin randevularini listele
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? petId,
        [FromQuery] AppointmentStatus? status)
    {
        var query = _appointmentService
            .GetOwnedAppointments(User)
            .AsNoTracking();

        // Hayvana gore filtrele
        if (petId.HasValue)
        {
            bool ownsPet = await _vaccinationService
                .GetAccessiblePets(User)
                .AnyAsync(p => p.Id == petId.Value);

            if (!ownsPet)
            {
                return NotFound(new
                {
                    message = "Evcil hayvan bulunamadı."
                });
            }

            query = query.Where(a =>
                a.PetId == petId.Value);
        }

        // Randevu durumuna gore filtrele
        if (status.HasValue)
        {
            if (!Enum.IsDefined(status.Value))
            {
                return BadRequest(new
                {
                    message = "Geçersiz randevu durumu."
                });
            }

            query = query.Where(a =>
                a.Status == status.Value);
        }

        var appointments = await ToDto(
            query.OrderByDescending(a => a.StartTime))
            .ToListAsync();

        return Ok(appointments);
    }

    // API uzerinden yeni randevu olustur
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(
    [FromBody] CreateAppointmentDto input)
{
    // Evcil hayvanin uyeye ait oldugunu kontrol et
    bool ownsPet = await _vaccinationService
        .GetAccessiblePets(User)
        .AnyAsync(p => p.Id == input.PetId!.Value);

    if (!ownsPet)
    {
        return NotFound(new
        {
            message = "Evcil hayvan bulunamadı."
        });
    }

    // Ortak randevu servisini kullan
    var result = await _appointmentService.CreateAsync(
        User,
        input.PetId!.Value,
        input.ServiceId!.Value,
        input.VeterinarianId!.Value,
        input.Date!.Value,
        input.StartTime!.Value,
        input.OwnerNote);

    if (result.Error != null ||
        !result.AppointmentId.HasValue)
    {
        return BadRequest(new
        {
            message = result.Error ??
                "Randevu oluşturulamadı."
        });
    }

    int id = result.AppointmentId.Value;

    // Olusturulan randevuyu DTO olarak getir
    var appointment = await ToDto(
        _appointmentService
            .GetOwnedAppointments(User)
            .AsNoTracking()
            .Where(a => a.Id == id))
        .FirstOrDefaultAsync();

    return CreatedAtAction(
        nameof(GetById),
        new { id },
        appointment);
}

    // Belirli bir randevunun detaylarini getir
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var query = _appointmentService
            .GetOwnedAppointments(User)
            .AsNoTracking()
            .Where(a => a.Id == id);

        var appointment = await ToDto(query)
            .FirstOrDefaultAsync();

        if (appointment == null)
        {
            return NotFound(new
            {
                message = "Randevu bulunamadı."
            });
        }

        return Ok(appointment);
    }

    // Secilen hizmete uygun veterinerleri listele
[HttpGet("veterinarians")]
public async Task<IActionResult> GetVeterinarians(
    [FromQuery] int serviceId)
{
    if (serviceId <= 0)
    {
        return BadRequest(new
        {
            message = "Geçerli bir hizmet seçilmelidir."
        });
    }

    var result = await _appointmentService
        .GetVeterinariansForServiceAsync(serviceId);

    if (result == null)
    {
        return NotFound(new
        {
            message = "Hizmet bulunamadı veya aktif değil."
        });
    }

    return Ok(result);
}

    // Uygun randevu saatlerini getir
    [HttpGet("available-slots")]
    public async Task<IActionResult> GetAvailableSlots(
        [FromQuery] int petId,
        [FromQuery] int serviceId,
        [FromQuery] int veterinarianId,
        [FromQuery] DateOnly? date)
    {
        if (petId <= 0 ||
            serviceId <= 0 ||
            veterinarianId <= 0 ||
            !date.HasValue)
        {
            return BadRequest(new
            {
                message = "Randevu bilgileri eksik veya geçersiz."
            });
        }

        bool ownsPet = await _vaccinationService
            .GetAccessiblePets(User)
            .AnyAsync(p => p.Id == petId);

        if (!ownsPet)
        {
            return NotFound(new
            {
                message = "Evcil hayvan bulunamadı."
            });
        }

        var result = await _appointmentService
            .GetAvailableSlotsAsync(
                User,
                petId,
                serviceId,
                veterinarianId,
                date.Value);

        if (result.Error != null)
        {
            return BadRequest(new
            {
                message = result.Error
            });
        }

        var response = new AvailableSlotsDto
        {
            PetId = petId,

            ServiceId = serviceId,

            VeterinarianId = veterinarianId,

            Date = date.Value,

            Slots = result.Slots
                .Select(s => s.ToString("HH:mm"))
                .ToList()
        };

        return Ok(response);
    }
}