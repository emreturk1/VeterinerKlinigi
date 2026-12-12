using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public record AppointmentSlotResult(
    IReadOnlyList<DateTime> Slots,
    string? Error = null);

public class AppointmentService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AppointmentService(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Uygun randevu saatlerini hesapla
    public async Task<AppointmentSlotResult>
        GetAvailableSlotsAsync(
            ClaimsPrincipal user,
            int petId,
            int serviceId,
            int veterinarianId,
            DateOnly date,
            int? excludeAppointmentId = null)
    {
        var userId = _userManager.GetUserId(user);

        // Kullanıcının yetkisini kontrol et
        if (user.Identity?.IsAuthenticated != true ||
            userId == null ||
            !user.IsInRole(RoleNames.Uye))
        {
            return Error("Bu işlem için üye olmalısınız.");
        }

        var now = AppointmentRules.GetClinicNow();
        var today = DateOnly.FromDateTime(now);

        // Tarih kontrolü
        if (!AppointmentRules.IsValidBookingDate(date, today))
        {
            return Error(
                "Randevu tarihi bugün ile 60 gün sonrası " +
                "arasında olmalıdır.");
        }

        // Hayvanın kullanıcıya ait olduğunu kontrol et
        bool ownsPet = await _context.Pets
            .AnyAsync(p =>
                p.Id == petId &&
                p.OwnerId == userId);

        if (!ownsPet)
        {
            return Error("Evcil hayvan bulunamadı.");
        }

        // Güncelleme sırasında hariç tutulacak randevuyu kontrol et
        if (excludeAppointmentId.HasValue)
        {
            bool canEdit = await _context.Appointments
                .AnyAsync(a =>
                    a.Id == excludeAppointmentId.Value &&
                    a.Pet!.OwnerId == userId &&
                    a.Status == AppointmentStatus.Pending &&
                    a.StartTime > now);

            if (!canEdit)
            {
                return Error("Düzenlenebilir randevu bulunamadı.");
            }
        }

        // Aktif hizmeti getir
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == serviceId &&
                s.IsActive);

        if (service == null)
        {
            return Error("Seçilen hizmet bulunamadı.");
        }

        if (service.DurationMinutes <= 0 ||
            service.DurationMinutes > 1440)
        {
            return Error("Hizmet süresi geçersiz.");
        }

        // Aktif veterineri getir
        var veterinarian = await _context.Veterinarians
            .AsNoTracking()
            .FirstOrDefaultAsync(v =>
                v.Id == veterinarianId &&
                v.IsActive &&
                v.ClinicId == service.ClinicId);

        if (veterinarian == null)
        {
            return Error("Seçilen veteriner bulunamadı.");
        }

        // Veteriner seçilen hizmeti verebiliyor mu?
        bool providesService =
            await _context.VeterinarianServices
                .AnyAsync(v =>
                    v.VeterinarianId == veterinarianId &&
                    v.ServiceId == serviceId);

        if (!providesService)
        {
            return Error(
                "Seçilen veteriner bu hizmeti vermemektedir.");
        }

        // Klinik çalışma saatlerini getir
        var workingHour = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(w =>
                w.ClinicId == service.ClinicId &&
                w.DayOfWeek == date.DayOfWeek);

        if (workingHour == null || workingHour.IsClosed)
        {
            return Error("Klinik seçilen tarihte kapalıdır.");
        }

        // Veterinerin aktif müsaitliklerini getir
        var availabilities =
            await _context.VeterinarianAvailabilities
                .AsNoTracking()
                .Where(v =>
                    v.VeterinarianId == veterinarianId &&
                    v.DayOfWeek == date.DayOfWeek &&
                    v.IsActive)
                .ToListAsync();

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        // Veterinerin ve hayvanın çakışabilecek randevularını getir
        var existingAppointments =
            await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Id != excludeAppointmentId &&
                    (a.VeterinarianId == veterinarianId ||
                     a.PetId == petId) &&
                    (a.Status == AppointmentStatus.Pending ||
                     a.Status == AppointmentStatus.Approved ||
                     a.Status == AppointmentStatus.Completed) &&
                    a.StartTime < dayEnd &&
                    a.EndTime > dayStart)
                .Select(a => new
                {
                    a.StartTime,
                    a.EndTime
                })
                .ToListAsync();

        var slots = new List<DateTime>();

        // Birbirine bitişik müsaitlik aralıklarını birleştir
        var intervals =
            new List<(DateTime Start, DateTime End)>();

        foreach (var availability in availabilities
            .OrderBy(a => a.StartTime))
        {
            var start = date.ToDateTime(
                availability.StartTime);

            var end = date.ToDateTime(
                availability.EndTime);

            var clinicStart = date.ToDateTime(
                workingHour.OpeningTime);

            var clinicEnd = date.ToDateTime(
                workingHour.ClosingTime);

            // Klinik saatleri ile sınırlandır
            if (start < clinicStart)
                start = clinicStart;

            if (end > clinicEnd)
                end = clinicEnd;

            if (end <= start)
                continue;

            if (intervals.Count > 0 &&
                start <= intervals[^1].End)
            {
                var last = intervals[^1];

                intervals[^1] = (
                    last.Start,
                    end > last.End ? end : last.End);
            }
            else
            {
                intervals.Add((start, end));
            }
        }

        // Her müsaitlik aralığı için uygun saatleri hesapla
        foreach (var interval in intervals)
        {
            var slotStart = interval.Start;

            while (slotStart < interval.End)
            {
                var slotEnd =
                    AppointmentRules.CalculateEndTime(
                        slotStart,
                        service.DurationMinutes);

                // Hizmet süresi müsaitliği aşmamalı
                if (slotEnd > interval.End)
                {
                    break;
                }

                // Mevcut randevularla çakışma kontrolü
                bool hasOverlap =
                    existingAppointments.Any(a =>
                        AppointmentRules.Overlaps(
                            slotStart,
                            slotEnd,
                            a.StartTime,
                            a.EndTime));

                // Geçmiş saatleri ve dolu saatleri ekleme
                if (slotStart > now && !hasOverlap)
                {
                    slots.Add(slotStart);
                }

                slotStart = slotStart.AddMinutes(
                    AppointmentRules.SlotIntervalMinutes);
            }
        }

        return new AppointmentSlotResult(
            slots.Distinct()
                .OrderBy(s => s)
                .ToList());
    }

    // Yeni randevu olustur
public async Task<(int? AppointmentId, string? Error)>
    CreateAsync(
        ClaimsPrincipal user,
        int petId,
        int serviceId,
        int veterinarianId,
        DateOnly date,
        TimeOnly startTime,
        string? ownerNote)
{
    if (ownerNote != null &&
        ownerNote.Length > 500)
    {
        return (null,
            "Randevu notu en fazla 500 karakter olabilir.");
    }

    try
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        // Uygun saatleri tekrar kontrol et
        var availableSlots = await GetAvailableSlotsAsync(
            user,
            petId,
            serviceId,
            veterinarianId,
            date);

        if (availableSlots.Error != null)
        {
            return (null, availableSlots.Error);
        }

        var appointmentStart =
            date.ToDateTime(startTime);

        if (!availableSlots.Slots.Contains(appointmentStart))
        {
            return (null,
                "Seçilen saat artık müsait değil. " +
                "Lütfen başka bir saat seçiniz.");
        }

        // Hizmetin guncel bilgilerini veritabanindan al
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == serviceId &&
                s.IsActive);

        if (service == null)
        {
            return (null, "Hizmet bulunamadı.");
        }

        // Randevu saati hala gelecekte mi?
        if (appointmentStart <=
            AppointmentRules.GetClinicNow())
        {
            return (null,
                "Geçmiş saatlere randevu alınamaz.");
        }

        var appointment = new Appointment
        {
            PetId = petId,
            ServiceId = serviceId,
            VeterinarianId = veterinarianId,

            StartTime = appointmentStart,

            EndTime = AppointmentRules.CalculateEndTime(
                appointmentStart,
                service.DurationMinutes),

            DurationMinutes = service.DurationMinutes,
            Price = service.Price,

            Status = AppointmentStatus.Pending,

            OwnerNote = ownerNote?.Trim(),

            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return (appointment.Id, null);
    }
    catch (DbUpdateException)
    {
        return (null,
            "Randevu kaydedilemedi. " +
            "Lütfen tekrar deneyiniz.");
    }
    catch (Microsoft.Data.Sqlite.SqliteException ex)
        when (ex.SqliteErrorCode == 5 ||
              ex.SqliteErrorCode == 6)
    {
        return (null,
            "Sistem şu anda başka bir kayıt işlemi yapıyor. " +
            "Lütfen tekrar deneyiniz.");
    }
}

// Randevu duzenlenebilir mi?
public static bool CanEdit(
    Appointment appointment,
    DateTime now)
{
    return appointment.Status == AppointmentStatus.Pending &&
           appointment.StartTime > now;
}

// Randevu iptal edilebilir mi?
public static bool CanCancel(
    Appointment appointment,
    DateTime now)
{
    return (appointment.Status == AppointmentStatus.Pending ||
            appointment.Status == AppointmentStatus.Approved) &&
           appointment.StartTime > now;
}

// Randevu silinebilir mi?
public static bool CanDelete(Appointment appointment)
{
    return appointment.Status == AppointmentStatus.Cancelled ||
           appointment.Status == AppointmentStatus.Rejected;
}

// Mevcut randevuyu guncelle
public async Task<(int? AppointmentId, string? Error)>
    UpdateAsync(
        ClaimsPrincipal user,
        int appointmentId,
        int petId,
        int serviceId,
        int veterinarianId,
        DateOnly date,
        TimeOnly startTime,
        string? ownerNote)
{
    var userId = _userManager.GetUserId(user);

    if (user.Identity?.IsAuthenticated != true ||
        userId == null ||
        !user.IsInRole(RoleNames.Uye))
    {
        return (null, "Bu işlem için yetkiniz bulunmuyor.");
    }

    if (ownerNote != null && ownerNote.Length > 500)
    {
        return (null,
            "Randevu notu en fazla 500 karakter olabilir.");
    }

    try
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.Pet!.OwnerId == userId);

        if (appointment == null)
        {
            return (null, "Randevu bulunamadı.");
        }

        if (!CanEdit(
            appointment,
            AppointmentRules.GetClinicNow()))
        {
            return (null,
                "Bu randevu artık düzenlenemez.");
        }

        // Duzenlenen randevuyu cakisma hesabindan cikar
        var availableSlots = await GetAvailableSlotsAsync(
            user,
            petId,
            serviceId,
            veterinarianId,
            date,
            excludeAppointmentId: appointmentId);

        if (availableSlots.Error != null)
        {
            return (null, availableSlots.Error);
        }

        var appointmentStart =
            date.ToDateTime(startTime);

        if (!availableSlots.Slots.Contains(appointmentStart))
        {
            return (null,
                "Seçilen saat müsait değil. " +
                "Lütfen başka bir saat seçiniz.");
        }

        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == serviceId &&
                s.IsActive);

        if (service == null)
        {
            return (null, "Hizmet bulunamadı.");
        }

        var now = AppointmentRules.GetClinicNow();

        if (!CanEdit(appointment, now) ||
            appointmentStart <= now)
        {
            return (null,
                "Randevu saati artık düzenlemeye uygun değil.");
        }

        // Randevu bilgilerini guncelle
        appointment.PetId = petId;
        appointment.ServiceId = serviceId;
        appointment.VeterinarianId = veterinarianId;

        appointment.StartTime = appointmentStart;

        appointment.EndTime =
            AppointmentRules.CalculateEndTime(
                appointmentStart,
                service.DurationMinutes);

        appointment.DurationMinutes =
            service.DurationMinutes;

        appointment.Price = service.Price;

        appointment.OwnerNote = ownerNote?.Trim();

        appointment.Status = AppointmentStatus.Pending;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return (appointment.Id, null);
    }
    catch (DbUpdateException)
    {
        return (null,
            "Randevu güncellenemedi. " +
            "Lütfen tekrar deneyiniz.");
    }
    catch (Microsoft.Data.Sqlite.SqliteException ex)
        when (ex.SqliteErrorCode == 5 ||
              ex.SqliteErrorCode == 6)
    {
        return (null,
            "Sistem başka bir kayıt işlemi yapıyor. " +
            "Lütfen tekrar deneyiniz.");
    }
}

    private static AppointmentSlotResult Error(
        string message)
    {
        return new AppointmentSlotResult(
            Array.Empty<DateTime>(),
            message);
    }
}