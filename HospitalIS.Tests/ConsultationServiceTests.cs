using HospitalIS.Application.DTOs.Consultations;
using HospitalIS.Application.Services.Consultations;
using HospitalIS.Domain.Entities;
using HospitalIS.Domain.Enums;
using HospitalIS.Infrastructure.Repositories;
using Moq;
using Xunit;
namespace HospitalIS.Tests;
public class ConsultationServiceTests
{
    private readonly Mock<IRepository<Consultation>> consultations = new();
    private readonly Mock<IRepository<AppointmentRequest>> appointments = new();
    private readonly Mock<IRepository<Diagnosis>> diagnoses = new();
    private ConsultationService Service() => new(consultations.Object, Mock.Of<IRepository<MedicalRecord>>(), appointments.Object, Mock.Of<IRepository<Patient>>(), Mock.Of<IRepository<Doctor>>(), diagnoses.Object);
    [Theory]
    [InlineData(AppointmentStatus.New, 2)]
    [InlineData(AppointmentStatus.Completed, 2)]
    [InlineData(AppointmentStatus.Confirmed, 3)]
    public async Task InvalidAppointmentOrDoctor_IsRejected(AppointmentStatus status, long actor)
    {
        appointments.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(new AppointmentRequest { Id = 1, DoctorId = 2, Status = status });
        await Assert.ThrowsAsync<Exception>(() => Service().CreateAsync(new CreateConsultationDto { AppointmentId = 1 }, actor));
        consultations.Verify(x => x.AddAsync(It.IsAny<Consultation>()), Times.Never());
    }
    [Theory]
    [InlineData(false, "Treatment")]
    [InlineData(true, " ")]
    public async Task CompletionRequiresDiagnosisAndTreatment(bool hasDiagnosis, string treatment)
    {
        var entity = new Consultation { Id = 1, AppointmentRequestId = 2, Status = ConsultationStatus.Scheduled };
        consultations.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(entity);
        appointments.Setup(x => x.GetByIdAsync(2)).ReturnsAsync(new AppointmentRequest { Id = 2, Status = AppointmentStatus.Confirmed });
        diagnoses.Setup(x => x.GetByIdAsync(3)).ReturnsAsync(new Diagnosis { Id = 3 });
        await Assert.ThrowsAsync<Exception>(() => Service().UpdateAsync(1, new UpdateConsultationDto { Status = (int)ConsultationStatus.Completed, DiagnosisId = hasDiagnosis ? 3L : null, TreatmentText = treatment }));
        Assert.Equal(ConsultationStatus.Scheduled, entity.Status);
        appointments.Verify(x => x.UpdateAsync(It.IsAny<AppointmentRequest>()), Times.Never());
    }
}
