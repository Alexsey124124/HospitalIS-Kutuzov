using System.Text;
using HospitalIS.Application.DTOs.Dispensary;
using HospitalIS.Application.DTOs.Reports;
using HospitalIS.Application.Services.Dispensary;
using HospitalIS.Application.Services.Reports;
using Moq;
using Xunit;
namespace HospitalIS.Tests;
public class ReportServiceTests
{
    [Fact] public async Task Filters_IncludeEndDateAndExcludeOtherDoctors()
    {
        var source = new Mock<IDispensaryService>();
        source.Setup(x => x.GetDoctorOptionsAsync()).ReturnsAsync(Array.Empty<IdNameOption>());
        source.Setup(x => x.GetDiagnosisOptionsAsync()).ReturnsAsync(Array.Empty<IdNameOption>());
        source.Setup(x => x.GetAllAsync()).ReturnsAsync(new[] {
            new DispensaryRecordDto { Id = 1, DoctorId = 2, StartDate = new DateTime(2026,1,31,18,0,0) },
            new DispensaryRecordDto { Id = 2, DoctorId = 3, StartDate = new DateTime(2026,1,15) },
            new DispensaryRecordDto { Id = 3, DoctorId = 2, StartDate = new DateTime(2026,2,1) }
        });
        var report = new DispensaryReport { DoctorId = 2, From = new DateTime(2026,1,1), To = new DateTime(2026,1,31) };
        await new ReportService(source.Object).LoadAsync(report, true);
        Assert.Equal(1L, Assert.Single(report.Records).Id);
    }
    [Fact] public void Summary_CountsUniquePatients()
    {
        var report = new DispensaryReport { Records = new() {
            new() { PatientId = 1, DiagnosisId = 2, Status = DispensaryStatuses.Observation },
            new() { PatientId = 1, DiagnosisId = 2, Status = DispensaryStatuses.Observation }
        }};
        Assert.Equal(1, report.Patients);
        Assert.Equal(1, report.ActivePatients);
        Assert.Equal(2, Assert.Single(report.Rows).Records);
    }
    [Fact] public void Csv_ContainsBomAndEscapesFormula()
    {
        var report = new DispensaryReport { Records = new() { new() { DiagnosisName = "=1+1", Status = DispensaryStatuses.Observation } } };
        var bytes = new ReportService(Mock.Of<IDispensaryService>()).ExportCsv(report);
        Assert.Equal(new byte[] { 239, 187, 191 }, bytes.Take(3).ToArray());
        Assert.Contains("\"'=1+1\"", Encoding.UTF8.GetString(bytes));
    }
}
