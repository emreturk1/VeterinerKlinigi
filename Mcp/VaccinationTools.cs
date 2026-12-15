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
public class VaccinationTools
{
    [McpServerTool(
        Name = "asi_takvimi",
        ReadOnly = true)]

    [Description(
        "Kullanıcının kendi evcil hayvanına ait aşı geçmişini, " +
        "yaklaşan aşıları ve geciken aşıları getirir.")]

    public static async Task<VaccinationCalendarDto> GetCalendar(
        ClaimsPrincipal? user,

        VaccinationService vaccinationService,

        [Description("Evcil hayvanın adı. Örneğin Pamuk.")]
        string? hayvanAdi = null,

        [Description("Biliniyorsa evcil hayvanın ID numarası.")]
        int? hayvanId = null)
    {
        // Kimlik ve rol kontrolu
        if (user?.Identity?.IsAuthenticated != true ||
            !user.IsInRole(RoleNames.Uye))
        {
            throw new McpException(
                "Bu işlem için üye hesabıyla giriş yapılmalıdır.");
        }

        if (!hayvanId.HasValue &&
            string.IsNullOrWhiteSpace(hayvanAdi))
        {
            throw new McpException(
                "Hayvan adı veya hayvan numarası girilmelidir.");
        }

        int petId;

        if (hayvanId.HasValue)
        {
            if (hayvanId.Value <= 0)
            {
                throw new McpException(
                    "Geçersiz hayvan numarası.");
            }

            petId = hayvanId.Value;
        }
        else
        {
            // Yalnizca kullanicinin kendi hayvanlarini getir
            var pets = await vaccinationService
                .GetAccessiblePets(user)
                .AsNoTracking()
                .Select(p => new
                {
                    p.Id,
                    p.Name
                })
                .ToListAsync();

            var compareInfo = CultureInfo
                .GetCultureInfo("tr-TR")
                .CompareInfo;

            var name = hayvanAdi!.Trim();

            var matches = pets
                .Where(p =>
                    compareInfo.Compare(
                        p.Name,
                        name,
                        CompareOptions.IgnoreCase) == 0 ||

                    string.Equals(
                        p.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matches.Count == 0)
            {
                throw new McpException(
                    "Bu isimde erişilebilir bir hayvan bulunamadı.");
            }

            if (matches.Count > 1)
            {
                var ids = string.Join(
                    ", ",
                    matches.Select(p => p.Id));

                throw new McpException(
                    "Aynı isimde birden fazla hayvan bulundu. " +
                    $"Hayvan numaraları: {ids}. " +
                    "Lütfen hayvanId parametresini kullanınız.");
            }

            petId = matches[0].Id;
        }

        // REST API ile ayni ortak servisi kullan
        var calendar = await vaccinationService
            .GetCalendarAsync(user, petId);

        if (calendar == null)
        {
            throw new McpException(
                "Evcil hayvan bulunamadı.");
        }

        return calendar;
    }
}