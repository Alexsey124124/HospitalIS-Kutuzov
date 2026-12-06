using System.Net;
using System.Text.RegularExpressions;
using HospitalIS.Domain.Enums;
using HospitalIS.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HospitalIS.Tests;

public class AppointmentWorkflowTests
{
    [Fact]
    public async Task DoctorCanConfirmOwnAppointmentUsingRenderedForm()
    {
        await using var application = new HospitalApplication();
        using var client = CreateClient(application);
        await SignInAsync(client, "ivanov");

        await using var scope = application.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();
        var id = await db.AppointmentRequests
            .Where(a => a.Doctor.Login == "ivanov" && a.Status == AppointmentStatus.New)
            .Select(a => a.Id).SingleAsync();
        var details = await client.GetStringAsync($"/Appointments/Details/{id}");
        var form = Regex.Match(details, """<form\b[^>]*action="(/Appointments/ChangeStatus[^"]*)"[^>]*>.*?</form>""",
            RegexOptions.Singleline);
        Assert.True(form.Success);

        using var payload = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["id"] = id.ToString(),
            ["status"] = ((int)AppointmentStatus.Confirmed).ToString(),
            ["__RequestVerificationToken"] = ReadToken(form.Value)
        });
        using var response = await client.PostAsync(form.Groups[1].Value, payload);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/Appointments/Details/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal(AppointmentStatus.Confirmed,
            await db.AppointmentRequests.Where(a => a.Id == id).Select(a => a.Status).SingleAsync());
    }

    [Fact]
    public async Task PatientCanSeeOwnProfileButCannotSeeAnotherPatientOrUseManagementActions()
    {
        await using var application = new HospitalApplication();
        using var client = CreateClient(application);
        await SignInAsync(client, "petrov");

        await using var scope = application.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();
        var patients = await db.Patients.Where(p => p.Login == "petrov" || p.Login == "sidorova")
            .ToDictionaryAsync(p => p.Login, p => p.Id);
        using var profile = await client.GetAsync("/Patients/Profile");
        Assert.Equal($"/Patients/Details/{patients["petrov"]}", profile.Headers.Location?.OriginalString);
        using var ownDetails = await client.GetAsync(profile.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, ownDetails.StatusCode);

        foreach (var path in new[] { $"/Patients/Details/{patients["sidorova"]}", "/Patients", "/Patients/Create" })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.NotNull(response.Headers.Location);
            Assert.Equal("/Account/AccessDenied", new Uri(client.BaseAddress!, response.Headers.Location).AbsolutePath);
        }
    }

    private static HttpClient CreateClient(HospitalApplication application) => application.CreateClient(new()
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    private static async Task SignInAsync(HttpClient client, string login)
    {
        var token = ReadToken(await client.GetStringAsync("/Account/Login"));
        using var payload = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Login"] = login,
            ["Password"] = "password123",
            ["__RequestVerificationToken"] = token
        });
        using var response = await client.PostAsync("/Account/Login", payload);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static string ReadToken(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success);
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private sealed class HospitalApplication : WebApplicationFactory<Program>
    {
        private readonly string _database = Path.Combine(Path.GetTempPath(), $"HospitalIS-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Hospital", $"Data Source={_database};Pooling=False");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider());
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            File.Delete(_database);
        }
    }
}
