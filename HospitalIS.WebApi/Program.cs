using HospitalIS.Application.Services.Appointments;
using HospitalIS.Application.Services.Auth;
using HospitalIS.Application.Services.Consultations;
using HospitalIS.Application.Services.Doctor;
using HospitalIS.Application.Services.Patients;
using HospitalIS.Application.Services.Specializations;
using HospitalIS.Infrastructure.Data;
using HospitalIS.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using HospitalIS.Application.Services.Dispensary;
using HospitalIS.Application.Services.Diagnoses;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("login", context => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
        { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddScoped<IDiagnosisService, DiagnosisService>();
builder.Services.AddScoped<IDispensaryService, DispensaryService>();
builder.Services.AddScoped<IConsultationService, ConsultationService>();

builder.Services.AddControllersWithViews(options =>
{
    var policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.Filters.Add(new AuthorizeFilter(policy));
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
});

// Cookie-аутентификация
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "HospitalIS.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Events.OnValidatePrincipal = async context =>
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<HospitalDbContext>();
            var principal = context.Principal;
            if (principal == null ||
                !long.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ||
                !await db.Users.AnyAsync(u => u.Id == id && u.IsActive))
                context.RejectPrincipal();
        };
    });

builder.Services.AddDbContext<HospitalDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var connectionString = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(
        configuration.GetConnectionString("Hospital") ?? "Data Source=hospital.db")
    {
        ForeignKeys = true
    };
    options.UseSqlite(connectionString.ToString());
});

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<ISpecializationService, SpecializationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IAuthService, AuthService>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();   
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();
    await DatabaseInitialization.MigrateAsync(context);
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    if (app.Environment.IsDevelopment())
    {
        await DbSeeder.SeedAsync(context);
        await ProcessSeeder.SeedAsync(context);
        await AuthSeeder.SeedDemoAsync(context, hasher.Hash);
    }
    else
    {
        await AuthSeeder.ConfigureAdministratorAsync(context, app.Configuration["BootstrapAdmin:Password"],
            hasher.Hash, hasher.Verify);
    }
}

app.Run();

public partial class Program { }
