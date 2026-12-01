using Microsoft.EntityFrameworkCore;

namespace HospitalIS.Infrastructure.Data;

public static class DatabaseIndexUpgrade
{
    public static async Task ApplyAsync(HospitalDbContext context)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            await context.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_Hospital_Users_Login ON Users (Login)");
            await context.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_Hospital_Diagnoses_MKBCode ON Diagnoses (MKBCode)");
            await context.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_Hospital_Consultations_Appointment ON Consultations (AppointmentRequestId)");
            await context.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_Hospital_Appointments_DoctorTime ON AppointmentRequests (DoctorId, AppointmentDateTime) WHERE Status <> 3");
            await context.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS UX_Hospital_Appointments_PatientTime ON AppointmentRequests (PatientId, AppointmentDateTime) WHERE Status <> 3");
            await transaction.CommitAsync();
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
        {
            await transaction.RollbackAsync();
            throw new InvalidOperationException("Не удалось обновить индексы базы данных. Проверьте существующие дубликаты и схему БД. Данные не удалены.", ex);
        }
    }
}
