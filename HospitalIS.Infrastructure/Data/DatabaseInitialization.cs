using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HospitalIS.Infrastructure.Data;

public static class DatabaseInitialization
{
    private const string InitialMigration = "20261111171505_InitialCreate";

    public static async Task MigrateAsync(HospitalDbContext context)
    {
        await context.Database.OpenConnectionAsync();
        try
        {
            await AdoptLegacyDatabaseAsync(context);
            await context.Database.MigrateAsync();
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }

    private static async Task AdoptLegacyDatabaseAsync(HospitalDbContext context)
    {
        if ((await context.Database.GetAppliedMigrationsAsync()).Any())
            return;

        var tables = await context.Database.SqlQueryRaw<string>("""
            SELECT name AS Value FROM sqlite_master
            WHERE type = 'table' AND name NOT LIKE 'sqlite_%'
              AND name NOT IN ('__EFMigrationsHistory', '__EFMigrationsLock')
            """).ToListAsync();
        if (tables.Count == 0)
            return;

        string[] legacyTables =
        [
            "Users", "Patients", "Doctors", "Administrators", "Specializations", "Diagnoses",
            "AppointmentRequests", "Consultations", "MedicalRecords", "DispensaryRecords"
        ];
        if (!new HashSet<string>(tables, StringComparer.OrdinalIgnoreCase).SetEquals(legacyTables))
            throw new InvalidOperationException("Схема существующей SQLite не соответствует начальной схеме HospitalIS.");

        // Записываем начальную миграцию для существующей схемы EnsureCreated, сохраняя данные.
        var history = context.GetService<IHistoryRepository>();
        await using var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlRawAsync(history.GetCreateIfNotExistsScript());
        await context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT OR IGNORE INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            VALUES ({InitialMigration}, {"10.0.1"})
            """);
        await transaction.CommitAsync();
    }
}
