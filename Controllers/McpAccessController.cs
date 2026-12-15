using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = RoleNames.Uye)]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public class McpAccessController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;

    private readonly SignInManager<IdentityUser> _signInManager;

    public McpAccessController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // MCP erisim sayfasini ac
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // Kullaniciya ozel MCP tokeni olustur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateToken()
    {
        if (!Request.IsHttps)
        {
            return BadRequest(new
            {
                message = "HTTPS bağlantısı gereklidir."
            });
        }

        var user = await _signInManager
            .ValidateSecurityStampAsync(User);

        if (user == null)
        {
            return Unauthorized();
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return Forbid();
        }

        bool isMember = await _userManager
            .IsInRoleAsync(
                user,
                RoleNames.Uye);

        if (!isMember)
        {
            return Forbid();
        }

        var principal = await _signInManager
            .CreateUserPrincipalAsync(user);

        return SignIn(principal, "McpBearer");
    }
}