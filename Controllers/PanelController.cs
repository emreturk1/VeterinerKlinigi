using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;

namespace VeterinerKlinigi.Controllers;

[Authorize]
public class PanelController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (User.IsInRole(RoleNames.Admin))
        {
            return RedirectToAction(nameof(Admin));
        }

        if (User.IsInRole(RoleNames.Veteriner))
        {
            return RedirectToAction(nameof(Veteriner));
        }

        if (User.IsInRole(RoleNames.Uye))
        {
            return RedirectToAction(nameof(Uye));
        }

        return Forbid();
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public IActionResult Admin()
    {
        return View();
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Veteriner)]
    public IActionResult Veteriner()
    {
        return View();
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Uye)]
    public IActionResult Uye()
    {
        return View();
    }
}