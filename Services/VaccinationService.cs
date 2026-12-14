using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class VaccinationService
{
    // Yetkili olunan hayvanin asi takvimini getir
public async Task<VaccinationCalendarDto?>
    GetCalendarAsync(
        ClaimsPrincipal user,
        int petId)
{
    var pet = await GetAccessiblePets(user)
        .AsNoTracking()
        .Include(p => p.Vaccinations)
        .FirstOrDefaultAsync(p => p.Id == petId);

    if (pet == null)
    {
        return null;
    }

    var today = DateOnly.FromDateTime(
        AppointmentRules.GetClinicNow());

    var records = pet.Vaccinations
        .OrderByDescending(v => v.VaccinationDate)
        .ToList();

    // Entity nesnelerini DTO nesnelerine donustur
    var history = records
        .Select(v => new VaccinationDto
        {
            Id = v.Id,

            PetId = v.PetId,

            VaccineName = v.VaccineName,

            VaccinationDate = v.VaccinationDate,

            NextDoseDate = v.NextDoseDate,

            Notes = v.Notes
        })
        .ToList();

    // Daha yeni bir uygulamasi bulunan eski dozlari ele
    var activeDoses = history
        .Where(v =>
            v.NextDoseDate.HasValue &&
            !history.Any(other =>
                string.Equals(
                    other.VaccineName,
                    v.VaccineName,
                    StringComparison.OrdinalIgnoreCase) &&
                other.VaccinationDate > v.VaccinationDate))
        .ToList();

    // Bugunku ve gelecekteki dozlar
    var upcoming = activeDoses
        .Where(v => v.NextDoseDate!.Value >= today)
        .OrderBy(v => v.NextDoseDate)
        .ToList();

    // Tarihi gecmis dozlar
    var overdue = activeDoses
        .Where(v => v.NextDoseDate!.Value < today)
        .OrderBy(v => v.NextDoseDate)
        .ToList();

    return new VaccinationCalendarDto
    {
        PetId = pet.Id,

        PetName = pet.Name,

        History = history,

        Upcoming = upcoming,

        Overdue = overdue
    };
}
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public VaccinationService(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Kullanicinin erisebilecegi hayvanlari getir
    public IQueryable<Pet> GetAccessiblePets(
        ClaimsPrincipal user,
        bool forWrite = false)
    {
        var userId = _userManager.GetUserId(user);

        if (userId == null)
        {
            return _context.Pets.Where(x => false);
        }

        // Admin butun hayvanlara erisebilir
        if (user.IsInRole(RoleNames.Admin))
        {
            return _context.Pets;
        }

        // Veteriner sadece kendi hastalarina erisebilir
        if (user.IsInRole(RoleNames.Veteriner))
        {
            return _context.Pets.Where(p =>
                _context.Appointments.Any(a =>
                    a.PetId == p.Id &&
                    (a.Status == AppointmentStatus.Approved ||
                     a.Status == AppointmentStatus.Completed) &&
                    _context.Veterinarians.Any(v =>
                        v.Id == a.VeterinarianId &&
                        v.UserId == userId &&
                        v.IsActive)));
        }

        // Uye sadece kendi hayvanlarini goruntuleyebilir
        if (user.IsInRole(RoleNames.Uye) && !forWrite)
        {
            return _context.Pets.Where(p =>
                p.OwnerId == userId);
        }

        return _context.Pets.Where(x => false);
    }

    // Erisilebilir asi kayitlarini getir
    public IQueryable<Vaccination> GetAccessibleVaccinations(
        ClaimsPrincipal user,
        bool forWrite = false)
    {
        var petIds = GetAccessiblePets(user, forWrite)
            .Select(p => p.Id);

        return _context.Vaccinations
            .Where(v => petIds.Contains(v.PetId));
    }

    // Asi tarihlerinin dogrulugunu kontrol et
    public static string? ValidateDates(
        DateOnly vaccinationDate,
        DateOnly? nextDoseDate,
        DateOnly today)
    {
        if (vaccinationDate == DateOnly.MinValue ||
            vaccinationDate > today)
        {
            return "Aşı tarihi geçerli olmalı ve " +
                   "gelecekte olmamalıdır.";
        }

        if (nextDoseDate.HasValue &&
            nextDoseDate.Value <= vaccinationDate)
        {
            return "Bir sonraki doz tarihi, " +
                   "aşı tarihinden sonra olmalıdır.";
        }

        return null;
    }

    // Asi kaydinin guncel durumunu hesapla
    public static string GetDoseStatus(
        Vaccination vaccination,
        IEnumerable<Vaccination> records,
        DateOnly today)
    {
        bool hasNewerRecord = records.Any(x =>
            x.Id != vaccination.Id &&
            string.Equals(
                x.VaccineName.Trim(),
                vaccination.VaccineName.Trim(),
                StringComparison.OrdinalIgnoreCase) &&
            (x.VaccinationDate > vaccination.VaccinationDate ||
             (x.VaccinationDate == vaccination.VaccinationDate &&
              x.Id > vaccination.Id)));

        if (hasNewerRecord)
        {
            return "Geçmiş kayıt";
        }

        if (!vaccination.NextDoseDate.HasValue)
        {
            return "Tarih belirtilmemiş";
        }

        int days = vaccination.NextDoseDate.Value.DayNumber -
                   today.DayNumber;

        if (days < 0)
        {
            return "Gecikmiş";
        }

        if (days == 0)
        {
            return "Bugün";
        }

        if (days <= 30)
        {
            return "Yaklaşan";
        }

        return "Planlandı";
    }
}