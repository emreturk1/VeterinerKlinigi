using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/vaccinations")]
[Authorize(Roles = RoleNames.Uye)]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public class VaccinationsApiController : ControllerBase
{
    private readonly VaccinationService _vaccinationService;

    public VaccinationsApiController(
        VaccinationService vaccinationService)
    {
        _vaccinationService = vaccinationService;
    }

    // Evcil hayvanin asi gecmisini ve takvimini getir
    [HttpGet("{petId:int}")]
    public async Task<IActionResult> GetCalendar(int petId)
    {
        if (petId <= 0)
        {
            return BadRequest(new
            {
                message = "Geçersiz evcil hayvan numarası."
            });
        }

        var calendar = await _vaccinationService
            .GetCalendarAsync(User, petId);

        if (calendar == null)
        {
            return NotFound(new
            {
                message = "Evcil hayvan bulunamadı."
            });
        }

        return Ok(calendar);
    }
}