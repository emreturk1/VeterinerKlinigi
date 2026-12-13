using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public VeterinariansController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Klinik kimligini getir
    private async Task<int?> GetClinicIdAsync()
    {
        return await _context.Clinics
            .Select(x => (int?)x.Id)
            .SingleOrDefaultAsync();
    }

    // Uzmanlik ve hizmet seceneklerini getir
    private async Task LoadOptionsAsync(
        VeterinarianFormViewModel model,
        int clinicId)
    {
        var specialties = await _context.Specialties
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync();

        model.SpecialtyOptions = specialties
            .Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.Name
            })
            .ToList();

        var services = await _context.Services
            .AsNoTracking()
            .Where(x => x.ClinicId == clinicId)
            .OrderBy(x => x.Name)
            .ToListAsync();

        model.ServiceOptions = services
            .Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.IsActive
                    ? x.Name
                    : x.Name + " (Pasif)"
            })
            .ToList();
    }

    // Veterinerleri listele
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var clinicId = await GetClinicIdAsync();

        if (clinicId == null)
        {
            return RedirectToAction("Index", "Clinics");
        }

        var veterinarians = await _context.Veterinarians
            .AsNoTracking()
            .Where(x => x.ClinicId == clinicId)
            .Include(x => x.User)
            .Include(x => x.VeterinarianSpecialties)
                .ThenInclude(x => x.Specialty)
            .Include(x => x.VeterinarianServices)
                .ThenInclude(x => x.Service)
            .OrderBy(x => x.FullName)
            .ToListAsync();

        return View(veterinarians);
    }

    // Veteriner detaylarini goster
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var clinicId = await GetClinicIdAsync();

        var veterinarian = await _context.Veterinarians
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.VeterinarianSpecialties)
                .ThenInclude(x => x.Specialty)
            .Include(x => x.VeterinarianServices)
                .ThenInclude(x => x.Service)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.ClinicId == clinicId);

        if (veterinarian == null)
        {
            return NotFound();
        }

        return View(veterinarian);
    }

    // Ekleme veya duzenleme formu
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        var clinicId = await GetClinicIdAsync();

        if (clinicId == null)
        {
            return RedirectToAction("Index", "Clinics");
        }

        var model = new VeterinarianFormViewModel();

        if (id.HasValue)
        {
            var veterinarian = await _context.Veterinarians
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.VeterinarianSpecialties)
                .Include(x => x.VeterinarianServices)
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    x.ClinicId == clinicId);

            if (veterinarian == null)
            {
                return NotFound();
            }

            model.Id = veterinarian.Id;
            model.FullName = veterinarian.FullName;
            model.Email = veterinarian.User?.Email;
            model.Phone = veterinarian.Phone;
            model.Biography = veterinarian.Biography;
            model.IsActive = veterinarian.IsActive;

            model.SelectedSpecialtyIds =
                veterinarian.VeterinarianSpecialties
                    .Select(x => x.SpecialtyId)
                    .ToList();

            model.SelectedServiceIds =
                veterinarian.VeterinarianServices
                    .Select(x => x.ServiceId)
                    .ToList();
        }

        await LoadOptionsAsync(model, clinicId.Value);

        return View("Form", model);
    }

    // Veteriner olustur veya guncelle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        [FromRoute] int? id,
        VeterinarianFormViewModel input)
    {
        input.Id = id;

        var clinicId = await GetClinicIdAsync();

        if (clinicId == null)
        {
            return RedirectToAction("Index", "Clinics");
        }

        Veterinarian? veterinarian = null;

        if (id.HasValue)
        {
            veterinarian = await _context.Veterinarians
                .Include(x => x.User)
                .Include(x => x.VeterinarianSpecialties)
                .Include(x => x.VeterinarianServices)
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    x.ClinicId == clinicId);

            if (veterinarian == null)
            {
                return NotFound();
            }

            // Duzenleme sirasinda hesap bilgilerini degistirme
            input.Email = veterinarian.User?.Email;
            input.Password = null;
            input.ConfirmPassword = null;

            ModelState.Remove(nameof(input.Email));
            ModelState.Remove(nameof(input.Password));
            ModelState.Remove(nameof(input.ConfirmPassword));
        }
        else
        {
            if (string.IsNullOrWhiteSpace(input.Email))
            {
                ModelState.AddModelError(
                    nameof(input.Email),
                    "E-posta adresi zorunludur.");
            }

            if (string.IsNullOrWhiteSpace(input.Password))
            {
                ModelState.AddModelError(
                    nameof(input.Password),
                    "Şifre zorunludur.");
            }

            if (string.IsNullOrWhiteSpace(input.ConfirmPassword))
            {
                ModelState.AddModelError(
                    nameof(input.ConfirmPassword),
                    "Şifre tekrarını giriniz.");
            }
        }

        await LoadOptionsAsync(input, clinicId.Value);

        input.SelectedSpecialtyIds =
            input.SelectedSpecialtyIds.Distinct().ToList();

        input.SelectedServiceIds =
            input.SelectedServiceIds.Distinct().ToList();

        // Gonderilen uzmanlik ve hizmet kimliklerini kontrol et
        if (input.SelectedSpecialtyIds.Any(id =>
            !input.SpecialtyOptions.Any(x =>
                x.Value == id.ToString())))
        {
            ModelState.AddModelError(
                nameof(input.SelectedSpecialtyIds),
                "Geçersiz uzmanlık alanı seçildi.");
        }

        if (input.SelectedServiceIds.Any(id =>
            !input.ServiceOptions.Any(x =>
                x.Value == id.ToString())))
        {
            ModelState.AddModelError(
                nameof(input.SelectedServiceIds),
                "Geçersiz hizmet seçildi.");
        }

        if (!ModelState.IsValid)
        {
            return View("Form", input);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        bool isNew = veterinarian == null;

        try
        {

            // Mevcut veterinerin randevularini koru
if (veterinarian != null)
{
    var protectedAppointments =
        await AppointmentProtection
            .GetProtectedAppointments(_context)
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == veterinarian.Id)
            .ToListAsync();

    // Randevusu olan veteriner pasif yapilamaz
    if (!input.IsActive &&
        protectedAppointments.Any())
    {
        ModelState.AddModelError(
            nameof(input.IsActive),
            "Bu veterinere ait bekleyen veya onaylanmış " +
            "randevular bulunmaktadır. " +
            "Veteriner pasif hale getirilemez.");
    }

    // Mevcut randevulara ait hizmetler kaldirilamaz
    var affectedAppointment = protectedAppointments
        .FirstOrDefault(a =>
            !input.SelectedServiceIds.Contains(a.ServiceId));

    if (affectedAppointment != null)
    {
        ModelState.AddModelError(
            nameof(input.SelectedServiceIds),
            $"#{affectedAppointment.Id} numaralı randevu " +
            "seçimden kaldırılan hizmeti kullanmaktadır. " +
            "Hizmet ataması kaldırılamaz.");
    }

    if (!ModelState.IsValid)
    {
        return View("Form", input);
    }
}
            if (veterinarian == null)
            {
                // Mevcut hesaplarin veteriner hesabina
                // donusturulmesini engelle
                var existingUser = await _userManager
                    .FindByEmailAsync(input.Email!.Trim());

                if (existingUser != null)
                {
                    ModelState.AddModelError(
                        nameof(input.Email),
                        "Bu e-posta adresi zaten kullanılmaktadır.");

                    return View("Form", input);
                }

                // Identity kullanicisini olustur
                var user = new IdentityUser
                {
                    UserName = input.Email!.Trim(),
                    Email = input.Email.Trim(),
                    LockoutEnabled = true
                };

                var createResult = await _userManager
                    .CreateAsync(user, input.Password!);

                if (!createResult.Succeeded)
                {
                    AddIdentityErrors(createResult);

                    return View("Form", input);
                }

                // Veteriner rolunu ata
                var roleResult = await _userManager
                    .AddToRoleAsync(user, RoleNames.Veteriner);

                if (!roleResult.Succeeded)
                {
                    AddIdentityErrors(roleResult);

                    return View("Form", input);
                }

                // Veteriner profilini olustur
                veterinarian = new Veterinarian
                {
                    ClinicId = clinicId.Value,
                    UserId = user.Id
                };

                _context.Veterinarians.Add(veterinarian);
            }

            veterinarian.FullName = input.FullName.Trim();
            veterinarian.Phone = input.Phone?.Trim();
            veterinarian.Biography = input.Biography?.Trim();
            veterinarian.IsActive = input.IsActive;

            // Artik secili olmayan uzmanliklari kaldir
            var removedSpecialties =
                veterinarian.VeterinarianSpecialties
                    .Where(x =>
                        !input.SelectedSpecialtyIds
                            .Contains(x.SpecialtyId))
                    .ToList();

            foreach (var item in removedSpecialties)
            {
                _context.VeterinarianSpecialties.Remove(item);
                veterinarian.VeterinarianSpecialties.Remove(item);
            }

            // Yeni uzmanliklari ekle
            foreach (var specialtyId in input.SelectedSpecialtyIds)
            {
                if (!veterinarian.VeterinarianSpecialties
                    .Any(x => x.SpecialtyId == specialtyId))
                {
                    veterinarian.VeterinarianSpecialties.Add(
                        new VeterinarianSpecialty
                        {
                            SpecialtyId = specialtyId
                        });
                }
            }

            // Artik secili olmayan hizmetleri kaldir
            var removedServices =
                veterinarian.VeterinarianServices
                    .Where(x =>
                        !input.SelectedServiceIds
                            .Contains(x.ServiceId))
                    .ToList();

            foreach (var item in removedServices)
            {
                _context.VeterinarianServices.Remove(item);
                veterinarian.VeterinarianServices.Remove(item);
            }

            // Yeni hizmetleri ekle
            foreach (var serviceId in input.SelectedServiceIds)
            {
                if (!veterinarian.VeterinarianServices
                    .Any(x => x.ServiceId == serviceId))
                {
                    veterinarian.VeterinarianServices.Add(
                        new VeterinarianService
                        {
                            ServiceId = serviceId
                        });
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] = isNew
                ? "Veteriner hesabı başarıyla oluşturuldu."
                : "Veteriner bilgileri başarıyla güncellendi.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Veteriner kaydedilemedi. Bilgileri kontrol ediniz.");

            return View("Form", input);
        }
    }

    // Veteriner silme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var clinicId = await GetClinicIdAsync();

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var veterinarian = await _context.Veterinarians
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.ClinicId == clinicId);

        if (veterinarian == null)
        {
            return NotFound();
        }

        bool hasAppointments = await _context.Appointments
            .AnyAsync(x => x.VeterinarianId == id);

        if (hasAppointments)
        {
            TempData["ErrorMessage"] =
                "Bu veterinere ait randevular bulunmaktadır. " +
                "Silmek yerine pasif hale getirebilirsiniz.";

            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager
            .FindByIdAsync(veterinarian.UserId);

        if (user == null)
        {
            TempData["ErrorMessage"] =
                "Veterinerin kullanıcı hesabı bulunamadı.";

            return RedirectToAction(nameof(Index));
        }

        // Farkli rollere sahip hesaplarin silinmesini engelle
        var roles = await _userManager.GetRolesAsync(user);

        if (roles.Count != 1 ||
            !roles.Contains(RoleNames.Veteriner))
        {
            TempData["ErrorMessage"] =
                "Bu kullanıcı hesabı güvenlik nedeniyle silinemedi.";

            return RedirectToAction(nameof(Index));
        }

        bool ownsPets = await _context.Pets
            .AnyAsync(x => x.OwnerId == user.Id);

        if (ownsPets)
        {
            TempData["ErrorMessage"] =
                "Kullanıcıya ait evcil hayvan kayıtları bulunmaktadır.";

            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Veterinarians.Remove(veterinarian);

            await _context.SaveChangesAsync();

            // Veteriner profilinden sonra Identity hesabini sil
            var deleteResult =
                await _userManager.DeleteAsync(user);

            if (!deleteResult.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "Veterinerin kullanıcı hesabı silinemedi.";

                return RedirectToAction(nameof(Index));
            }

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Veteriner ve kullanıcı hesabı başarıyla silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "Veteriner ilişkili kayıtlar nedeniyle silinemedi.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Identity hata mesajlarini Turkcelestir
    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            string message = error.Code switch
            {
                "DuplicateEmail" =>
                    "Bu e-posta adresi zaten kullanılmaktadır.",

                "DuplicateUserName" =>
                    "Bu kullanıcı adı zaten kullanılmaktadır.",

                "InvalidEmail" =>
                    "Geçerli bir e-posta adresi giriniz.",

                "InvalidUserName" =>
                    "Geçerli bir kullanıcı adı giriniz.",

                "PasswordTooShort" =>
                    "Şifre en az 6 karakter olmalıdır.",

                "PasswordRequiresDigit" =>
                    "Şifre en az bir rakam içermelidir.",

                "PasswordRequiresUpper" =>
                    "Şifre en az bir büyük harf içermelidir.",

                "PasswordRequiresLower" =>
                    "Şifre en az bir küçük harf içermelidir.",

                "PasswordRequiresNonAlphanumeric" =>
                    "Şifre en az bir özel karakter içermelidir.",

                _ => "Kullanıcı hesabı işlemi tamamlanamadı."
            };

            ModelState.AddModelError(string.Empty, message);
        }
    }
}