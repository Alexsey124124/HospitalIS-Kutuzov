using HospitalIS.Application.DTOs.Reports;
using HospitalIS.Application.Services.Dispensary;
using System.Text;
namespace HospitalIS.Application.Services.Reports;
public class ReportService(IDispensaryService dispensary)
{
    public async Task LoadAsync(DispensaryReport report, bool valid)
    {
        report.Doctors = await dispensary.GetDoctorOptionsAsync();
        report.Diagnoses = await dispensary.GetDiagnosisOptionsAsync();
        if (!valid) return;
        report.Records = (await dispensary.GetAllAsync()).Where(r =>
            (!report.From.HasValue || r.StartDate.Date >= report.From.Value.Date) &&
            (!report.To.HasValue || r.StartDate.Date <= report.To.Value.Date) &&
            (!report.DoctorId.HasValue || r.DoctorId == report.DoctorId.Value) &&
            (!report.DiagnosisId.HasValue || r.DiagnosisId == report.DiagnosisId.Value) &&
            (string.IsNullOrEmpty(report.Status) || r.Status == report.Status)).ToList();
    }
    public byte[] ExportCsv(DispensaryReport report)
    {
        var csv = new StringBuilder("Диагноз;Статус;Записей;Уникальных пациентов\r\n");
        foreach (var row in report.Rows)
            csv.Append($"{Cell(row.Diagnosis)};{Cell(row.Status)};{row.Records};{row.Patients}\r\n");
        return new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }
    private static string Cell(string value)
    {
        if (value.Length > 0 && ("=+-@\t\r\n".Contains(value[0]) || value.TrimStart().StartsWith('=') || value.TrimStart().StartsWith('+') || value.TrimStart().StartsWith('-') || value.TrimStart().StartsWith('@'))) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
