using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ApplicationDbContext _context;

    public RegisterModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string ReturnUrl { get; private set; } = "/";

    public class InputModel
    {
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        [StringLength(100)]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 6,
            ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifrenizi tekrar giriniz.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password),
            ErrorMessage = "Şifreler birbiriyle uyuşmuyor.")]
        [Display(Name = "Şifre Tekrar")]
        public string ConfirmPassword { get; set; }
            = string.Empty;
    }

    public IActionResult OnGet(string? returnUrl = null)
    {
        ReturnUrl = GetSafeReturnUrl(returnUrl);

        if (User.Identity?.IsAuthenticated == true)
        {
            return LocalRedirect(ReturnUrl);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(
        string? returnUrl = null)
    {
        ReturnUrl = GetSafeReturnUrl(returnUrl);

        if (User.Identity?.IsAuthenticated == true)
        {
            return LocalRedirect(ReturnUrl);
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = new IdentityUser
        {
            UserName = Input.Email.Trim(),
            Email = Input.Email.Trim(),
            LockoutEnabled = true
        };

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var result = await _userManager.CreateAsync(
            user, Input.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    TranslateError(error.Code));
            }

            return Page();
        }

        // Yeni kaydolan herkes Uye rolune sahip olur.
        var roleResult = await _userManager.AddToRoleAsync(
            user, RoleNames.Uye);

        if (!roleResult.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                "Üyelik oluşturulamadı. Lütfen tekrar deneyiniz.");

            return Page();
        }

        await transaction.CommitAsync();

        await _signInManager.SignInAsync(
            user, isPersistent: false);

        return LocalRedirect(ReturnUrl);
    }

    private string GetSafeReturnUrl(string? returnUrl)
{
    return returnUrl != null && Url.IsLocalUrl(returnUrl)
        ? returnUrl
        : Url.Action("Index", "Panel", new { area = "" })
            ?? Url.Content("~/");
}

    private static string TranslateError(string code)
    {
        return code switch
        {
            "DuplicateEmail" or "DuplicateUserName"
                => "Bu e-posta ile kayıt oluşturulamıyor.",

            "PasswordTooShort"
                => "Şifre en az 6 karakter olmalıdır.",

            "PasswordRequiresDigit"
                => "Şifre en az bir rakam içermelidir.",

            "PasswordRequiresUpper"
                => "Şifre en az bir büyük harf içermelidir.",

            "PasswordRequiresLower"
                => "Şifre en az bir küçük harf içermelidir.",

            "PasswordRequiresNonAlphanumeric"
                => "Şifre en az bir özel karakter içermelidir.",

            _ => "Kayıt işlemi gerçekleştirilemedi."
        };
    }
}