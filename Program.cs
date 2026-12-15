using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Constants;
using ModelContextProtocol.AspNetCore;
using VeterinerKlinigi.Mcp;

var builder = WebApplication.CreateBuilder(args);

// Veritabani baglantisi
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Veritabani baglanti bilgisi bulunamadi.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity ve kullanici ayarlari
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    // Parola guvenlik kurallari
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    // Kullanici ayarlari
    options.User.RequireUniqueEmail = true;

    // Hatali girislerde hesap kilitleme
    options.Lockout.DefaultLockoutTimeSpan =
        TimeSpan.FromMinutes(5);

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<PetPhotoService>();
builder.Services.AddScoped<VaccinationService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<ReportService>();

// MCP icin ayri Bearer Token kimlik dogrulamasi
builder.Services.AddAuthentication()
    .AddBearerToken("McpBearer", options =>
    {
        options.BearerTokenExpiration =
            TimeSpan.FromMinutes(30);

        options.RefreshTokenExpiration =
            TimeSpan.FromMinutes(30);
    });

// MCP erisim politikasi
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpMember", policy =>
    {
        policy.AddAuthenticationSchemes("McpBearer");

        policy.RequireAuthenticatedUser();

        policy.RequireRole(RoleNames.Uye);

        // Kullanicinin hesabini ve yetkisini yeniden kontrol et
        policy.RequireAssertion(async authorizationContext =>
        {
            if (authorizationContext.Resource
                is not HttpContext httpContext)
            {
                return false;
            }

            if (!httpContext.Request.IsHttps)
            {
                return false;
            }

            var signInManager = httpContext.RequestServices
                .GetRequiredService<SignInManager<IdentityUser>>();

            var userManager = httpContext.RequestServices
                .GetRequiredService<UserManager<IdentityUser>>();

            var user = await signInManager
                .ValidateSecurityStampAsync(
                    authorizationContext.User);

            if (user == null)
            {
                return false;
            }

            if (await userManager.IsLockedOutAsync(user))
            {
                return false;
            }

            return await userManager.IsInRoleAsync(
                user,
                RoleNames.Uye);
        });
    });
});

// MCP sunucusunu yapilandir
builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.SessionMode =
            HttpServerSessionMode.Stateless;
    })
    .WithTools<VaccinationTools>()
    .WithTools<AppointmentTools>();

var app = builder.Build();

// Kullanici rolleri ve baslangic admin hesabi
await IdentitySeeder.SeedAsync(app);

// HTTP isteklerinin yapilandirilmasi
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
// Yetkilendirme ile korunan MCP endpoint'i
app.MapMcp("/mcp")
    .RequireAuthorization("McpMember");
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
    .WithStaticAssets();

app.Run();