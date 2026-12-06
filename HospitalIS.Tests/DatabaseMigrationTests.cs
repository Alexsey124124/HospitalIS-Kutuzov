using HospitalIS.Domain.Entities;
using HospitalIS.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HospitalIS.Tests;

public class DatabaseMigrationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MigrationPreservesDoctorsAndRejectsDeletionOfUsedSpecialization(bool isLegacyDatabase)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        await using var db = new HospitalDbContext(new DbContextOptionsBuilder<HospitalDbContext>()
            .UseSqlite(connection).Options);

        if (isLegacyDatabase)
        {
            await db.GetService<IMigrator>().MigrateAsync("20261111171505_InitialCreate");
            await AddDoctorAsync(db);
            await db.Database.ExecuteSqlRawAsync("""
                DROP TABLE "__EFMigrationsHistory";
                CREATE UNIQUE INDEX UX_Hospital_Users_Login ON Users (Login);
                """);
        }

        await DatabaseInitialization.MigrateAsync(db);
        if (!isLegacyDatabase)
            await AddDoctorAsync(db);
        await DatabaseInitialization.MigrateAsync(db);

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var doctor = await db.Doctors.AsNoTracking().SingleAsync();
        Assert.Equal("doctor", doctor.Login);
        await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM Specializations WHERE Id = {doctor.SpecializationId}"));
        Assert.True(await db.Doctors.AnyAsync());
    }

    private static async Task AddDoctorAsync(HospitalDbContext db)
    {
        db.Doctors.Add(new Doctor
        {
            Login = "doctor",
            Specialization = new Specialization { Name = "Specialization" }
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }
}
