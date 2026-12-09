using Microsoft.AspNetCore.Identity;
using VeterinerKlinigi.Constants;

namespace VeterinerKlinigi.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        // Sistemde bulunacak roller
        string[] roles =
        {
            RoleNames.Admin,
            RoleNames.Veteriner,
            RoleNames.Uye
        };

        // Roller yoksa olustur
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                CheckResult(result);
            }
        }

        // Odev icin admin hesabi yalnizca
        // gelistirme ortaminda olusturulur.
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        var adminEmail =
            app.Configuration["SeedAdmin:Email"];

        var adminPassword =
            app.Configuration["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(adminEmail) &&
            string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(adminEmail) ||
            string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException(
                "Admin hesap ayarlari eksik.");
        }

        // Admin hesabinin mevcut olup olmadigini kontrol et
        var existingUser =
            await userManager.FindByEmailAsync(adminEmail);

        if (existingUser != null)
        {
            if (!await userManager.IsInRoleAsync(
                existingUser, RoleNames.Admin))
            {
                throw new InvalidOperationException(
                    "Admin e-posta adresi baska bir hesaba ait.");
            }

            return;
        }

        var admin = new IdentityUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            LockoutEnabled = true
        };

        // Odevin zorunlu kildigi kisa admin parolasi
        // icin sadece baslangic hesabina ozel istisna.
        admin.PasswordHash =
            userManager.PasswordHasher.HashPassword(
                admin, adminPassword);

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        await using var transaction =
            await db.Database.BeginTransactionAsync();

        var createResult =
            await userManager.CreateAsync(admin);

        CheckResult(createResult);

        var roleResult = await userManager.AddToRoleAsync(
            admin, RoleNames.Admin);

        CheckResult(roleResult);

        await transaction.CommitAsync();
    }

    private static void CheckResult(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(", ",
                result.Errors.Select(x => x.Description));

            throw new InvalidOperationException(errors);
        }
    }
}