using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

[McpServerToolType]
public class AppointmentTools
{
    // Uygun veterinerleri ve randevu saatlerini getir
[McpServerTool(
    Name = "uygun_saatler",
    ReadOnly = true)]
[Description(
    "Kullanıcının kendi evcil hayvanı için seçilen hizmet " +
    "ve tarihte uygun veterinerleri, randevu saatlerini, " +
    "hizmet süresini ve ücretini getirir.")]

public static async Task<McpAvailabilityDto> GetAvailableSlots(
    ClaimsPrincipal? user,

    AppointmentService appointmentService,

    VaccinationService vaccinationService,

    [Description("Kullanıcıya ait evcil hayvanın ID numarası.")]
    int hayvanId,

    [Description("Alınmak istenen hizmetin ID numarası.")]
    int hizmetId,

    [Description("Randevu tarihi. Format: yyyy-MM-dd.")]
    string tarih)
{
    // Kimlik ve rol kontrolu
    if (user?.Identity?.IsAuthenticated != true ||
        !user.IsInRole(RoleNames.Uye))
    {
        throw new McpException(
            "Bu işlem için üye hesabıyla giriş yapılmalıdır.");
    }

    // Parametre kontrolu
    if (hayvanId <= 0 || hizmetId <= 0)
    {
        throw new McpException(
            "Hayvan ve hizmet numaraları geçerli olmalıdır.");
    }

    // Tarih formatini kontrol et
    if (!DateOnly.TryParseExact(
        tarih,
        "yyyy-MM-dd",
        CultureInfo.InvariantCulture,
        DateTimeStyles.None,
        out var date))
    {
        throw new McpException(
            "Tarih yyyy-MM-dd formatında olmalıdır.");
    }

    var today = DateOnly.FromDateTime(
        AppointmentRules.GetClinicNow());

    if (date < today ||
        date > today.AddDays(AppointmentRules.MaxBookingDays))
    {
        throw new McpException(
            "Randevu tarihi izin verilen tarih aralığında olmalıdır.");
    }

    // Hayvanin kullaniciya ait oldugunu kontrol et
    bool ownsPet = await vaccinationService
        .GetAccessiblePets(user)
        .AnyAsync(p => p.Id == hayvanId);

    if (!ownsPet)
    {
        throw new McpException(
            "Evcil hayvan bulunamadı.");
    }

    // Secilen hizmeti verebilen veterinerleri getir
    var service = await appointmentService
        .GetVeterinariansForServiceAsync(hizmetId);

    if (service == null)
    {
        throw new McpException(
            "Hizmet bulunamadı veya aktif değil.");
    }

    var response = new McpAvailabilityDto
    {
        PetId = hayvanId,

        ServiceId = hizmetId,

        Date = date,

        DurationMinutes = service.DurationMinutes,

        Price = service.Price
    };

    // Her veteriner icin uygun saatleri hesapla
    foreach (var veterinarian in service.Veterinarians)
    {
        var result = await appointmentService
            .GetAvailableSlotsAsync(
                user,
                hayvanId,
                hizmetId,
                veterinarian.Id,
                date);

        response.Veterinarians.Add(
            new McpVeterinarianAvailabilityDto
            {
                VeterinarianId = veterinarian.Id,

                VeterinarianName = veterinarian.Name,

                Slots = result.Slots
                    .Select(s => s.ToString(
                        "HH:mm",
                        CultureInfo.InvariantCulture))
                    .ToList(),

                Message = result.Error ??
                    (result.Slots.Count == 0
                        ? "Uygun saat bulunamadı."
                        : null)
            });
    }

    return response;
}

// MCP uzerinden yeni randevu olustur
[McpServerTool(
    Name = "randevu_olustur",
    ReadOnly = false,
    Destructive = false,
    Idempotent = false)]
[Description(
    "Kullanıcının kendi evcil hayvanına yeni randevu oluşturur. " +
    "Bu araç veritabanına kayıt ekler. Çağırmadan önce " +
    "kullanıcıya randevu bilgilerini göster ve onayını al. " +
    "Randevu Bekliyor durumunda oluşturulur.")]

public static async Task<McpAppointmentCreatedDto> CreateAppointment(
    ClaimsPrincipal? user,

    AppointmentService appointmentService,

    VaccinationService vaccinationService,

    [Description("Kullanıcıya ait evcil hayvanın ID numarası.")]
    int hayvanId,

    [Description("Hizmetin ID numarası.")]
    int hizmetId,

    [Description("Veterinerin ID numarası.")]
    int veterinerId,

    [Description("Randevu tarihi. Format: yyyy-MM-dd.")]
    string tarih,

    [Description("Randevu başlangıç saati. Format: HH:mm.")]
    string saat,

    [Description("Kullanıcının randevu oluşturmayı onaylayıp onaylamadığı.")]
    bool onay,

    [Description("Varsa kullanıcının randevuya ilişkin açıklaması.")]
    string? not = null)
{
    // Kimlik ve rol kontrolu
    if (user?.Identity?.IsAuthenticated != true ||
        !user.IsInRole(RoleNames.Uye))
    {
        throw new McpException(
            "Bu işlem için üye hesabıyla giriş yapılmalıdır.");
    }

    // Kullanici onayini kontrol et
    if (!onay)
    {
        throw new McpException(
            "Randevu oluşturmak için kullanıcı onayı gereklidir.");
    }

    if (hayvanId <= 0 ||
        hizmetId <= 0 ||
        veterinerId <= 0)
    {
        throw new McpException(
            "Hayvan, hizmet ve veteriner numaraları geçersiz.");
    }

    // Tarih formatini kontrol et
    if (!DateOnly.TryParseExact(
        tarih,
        "yyyy-MM-dd",
        CultureInfo.InvariantCulture,
        DateTimeStyles.None,
        out var date))
    {
        throw new McpException(
            "Tarih yyyy-MM-dd formatında olmalıdır.");
    }

    // Saat formatini kontrol et
    if (!TimeOnly.TryParseExact(
        saat,
        "HH:mm",
        CultureInfo.InvariantCulture,
        DateTimeStyles.None,
        out var startTime))
    {
        throw new McpException(
            "Saat HH:mm formatında olmalıdır.");
    }

    // Randevu notunu kontrol et
    not = not?.Trim();

    if (not != null && not.Length > 500)
    {
        throw new McpException(
            "Randevu notu en fazla 500 karakter olabilir.");
    }

    // Hayvan sahipligini kontrol et
    bool ownsPet = await vaccinationService
        .GetAccessiblePets(user)
        .AnyAsync(p => p.Id == hayvanId);

    if (!ownsPet)
    {
        throw new McpException(
            "Evcil hayvan bulunamadı.");
    }

    // MVC ve REST API ile ayni servisi kullan
    var result = await appointmentService.CreateAsync(
        user,
        hayvanId,
        hizmetId,
        veterinerId,
        date,
        startTime,
        not);

    if (result.Error != null ||
        !result.AppointmentId.HasValue)
    {
        throw new McpException(
            result.Error ??
            "Randevu oluşturulamadı.");
    }

    // Olusturulan randevuyu getir
    var appointment = await appointmentService
        .GetOwnedAppointments(user)
        .AsNoTracking()
        .FirstOrDefaultAsync(a =>
            a.Id == result.AppointmentId.Value);

    if (appointment == null)
    {
        throw new McpException(
            "Randevu oluşturuldu ancak detayları getirilemedi. " +
            $"Randevu numarası: {result.AppointmentId.Value}");
    }

    return new McpAppointmentCreatedDto
    {
        AppointmentId = appointment.Id,

        PetId = appointment.PetId,

        ServiceId = appointment.ServiceId,

        VeterinarianId = appointment.VeterinarianId,

        StartTime = appointment.StartTime,

        EndTime = appointment.EndTime,

        Price = appointment.Price,

        Status = (int)appointment.Status,

        Message =
            "Randevu başarıyla oluşturuldu. " +
            "Veteriner veya admin onayı bekleniyor."
    };
}

}