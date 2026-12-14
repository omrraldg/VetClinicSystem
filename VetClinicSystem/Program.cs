using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Mcp;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services.Implementations;
using VetClinicSystem.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// 1. Veritabanı (PostgreSQL) bağlantısı
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Uygulama Servis Katmanı (MVC, REST API ve MCP aynı servisleri kullanır)
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianManagementService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IReportService, ReportService>();

// 2. ASP.NET Core Identity ve Rol Yapılandırması
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Ödev gereksinimi olan "sau" şifresine izin vermek için şifre kurallarını sadeleştiriyoruz
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Giriş yapmayan veya yetkisiz kullanıcıların yönlendirileceği sayfalar
// API ve MCP isteklerinde HTML yönlendirmesi (302) yerine doğru HTTP durum kodları (401 / 403) döndürülür
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

// 4. MCP (Model Context Protocol) Sunucusu ve Kullanıcı Bazlı Bearer Token Yetkilendirmesi
builder.Services.AddHttpContextAccessor();
builder.Services.AddDataProtection();
builder.Services.AddSingleton<McpTokenService>();

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenAuthenticationHandler>(
        McpTokenAuthenticationHandler.SchemeName,
        _ => { });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpPolicy", policy =>
    {
        policy.AddAuthenticationSchemes(
            McpTokenAuthenticationHandler.SchemeName,
            IdentityConstants.ApplicationScheme);
        policy.RequireAuthenticatedUser();
    });

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Uygulama başlarken rolleri (Admin, Veteriner, Uye) ve varsayılan Admin hesabını oluştur
await DbInitializer.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// ÖNEMLİ: Authentication (Kimsin?) her zaman Authorization'dan (Yetkin var mı?) önce gelmelidir!
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// MCP ucu yetkilendirme ile korunur (Bearer Token veya oturum cookie'si zorunlu)
app.MapMcp("/mcp").RequireAuthorization("McpPolicy");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
