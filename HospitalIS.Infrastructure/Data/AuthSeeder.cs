using HospitalIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HospitalIS.Infrastructure.Data;

public static class AuthSeeder
{
    private const string DemoAdminPassword = "admin123";
    private const string DemoUserPassword = "password123";
    private static readonly string[] DemoLogins =
    [
        "ivanov", "smirnova", "kuznetsov", "volkova", "morozov", "lebedeva",
        "petrov", "sidorova", "sokolov", "egorova", "nikitin", "orlova"
    ];

    public static async Task SeedDemoAsync(HospitalDbContext context, Func<string, string> hash)
    {
        if (!await context.Users.AnyAsync(u => u.Login == "admin"))
            context.Users.Add(CreateAdministrator(hash(DemoAdminPassword)));

        var users = await context.Users.Where(u => DemoLogins.Contains(u.Login) && u.PasswordHash == "changeme").ToListAsync();
        foreach (var user in users)
            user.PasswordHash = hash(DemoUserPassword);
        await context.SaveChangesAsync();
    }

    public static async Task ConfigureAdministratorAsync(HospitalDbContext context, string? password,
        Func<string, string> hash, Func<string, string, bool> verify)
    {
        if (password != null && (string.IsNullOrWhiteSpace(password) || password.Length < 12 ||
            password == DemoAdminPassword || password == DemoUserPassword))
            throw new InvalidOperationException("BootstrapAdmin:Password должен содержать не менее 12 символов и отличаться от демопаролей.");

        var admin = await context.Users.FirstOrDefaultAsync(u => u.Login == "admin");
        if (admin == null && password != null)
            context.Users.Add(CreateAdministrator(hash(password)));
        else if (admin is Administrator && verify(DemoAdminPassword, admin.PasswordHash))
        {
            admin.IsActive = password != null;
            if (password != null)
                admin.PasswordHash = hash(password);
        }

        var demoUsers = await context.Users.Where(u => u.IsActive && DemoLogins.Contains(u.Login)).ToListAsync();
        foreach (var user in demoUsers)
            if (verify(DemoUserPassword, user.PasswordHash))
                user.IsActive = false;
        await context.SaveChangesAsync();
    }

    private static Administrator CreateAdministrator(string passwordHash) => new()
    {
        Login = "admin",
        PasswordHash = passwordHash,
        Role = "Administrator",
        LastName = "Администратор",
        FirstName = "Системный",
        Position = "Системный администратор",
        IsActive = true,
        RegistrationDate = DateTime.Now
    };
}
