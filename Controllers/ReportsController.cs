using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class ReportsController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}