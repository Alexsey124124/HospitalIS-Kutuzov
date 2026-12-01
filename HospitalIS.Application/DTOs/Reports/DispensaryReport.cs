using HospitalIS.Application.DTOs.Dispensary;
namespace HospitalIS.Application.DTOs.Reports;
public class DispensaryReport
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public long? DoctorId { get; set; }
    public long? DiagnosisId { get; set; }
    public string? Status { get; set; }
    public IEnumerable<IdNameOption> Doctors { get; set; } = [];
    public IEnumerable<IdNameOption> Diagnoses { get; set; } = [];
    public List<DispensaryRecordDto> Records { get; set; } = [];
    public IEnumerable<ReportRow> Rows => Records.GroupBy(r => new { r.DiagnosisId, r.DiagnosisName, r.Status })
        .Select(g => new ReportRow(g.Key.DiagnosisName, g.Key.Status, g.Count(), g.Select(r => r.PatientId).Distinct().Count()))
        .OrderBy(r => r.Diagnosis).ThenBy(r => r.Status);
    public int Patients => Records.Select(r => r.PatientId).Distinct().Count();
    public int ActivePatients => Records.Where(r => r.Status == DispensaryStatuses.Observation).Select(r => r.PatientId).Distinct().Count();
}
public record ReportRow(string Diagnosis, string Status, int Records, int Patients);
