using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = RoleNames.Admin)]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public class ReportsApiController : ControllerBase
{
    private readonly ReportService _reportService;

    public ReportsApiController(
        ReportService reportService)
    {
        _reportService = reportService;
    }

    // Genel klinik raporunu getir
    [HttpGet("clinic")]
    public async Task<IActionResult> GetClinicReport(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate)
    {
        var result = await _reportService
            .GetClinicReportAsync(
                startDate,
                endDate);

        if (result.Error != null)
        {
            return BadRequest(new
            {
                message = result.Error
            });
        }

        return Ok(result.Report);
    }
}