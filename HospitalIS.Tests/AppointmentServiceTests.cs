using System.Linq.Expressions;
using HospitalIS.Application.DTOs.Appointments;
using HospitalIS.Application.Services.Appointments;
using HospitalIS.Domain.Entities;
using HospitalIS.Domain.Enums;
using HospitalIS.Infrastructure.Repositories;
using Moq;
using Xunit;
namespace HospitalIS.Tests;
public class AppointmentServiceTests
{
    private readonly Mock<IRepository<AppointmentRequest>> appointments = new();
    private readonly Mock<IRepository<Patient>> patients = new();
    private readonly Mock<IRepository<Doctor>> doctors = new();
    private readonly AppointmentService service;
    public AppointmentServiceTests()
    {
        patients.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(new Patient { Id = 1 });
        doctors.Setup(x => x.GetByIdAsync(2)).ReturnsAsync(new Doctor { Id = 2, IsActive = true });
        appointments.Setup(x => x.FindAsync(It.IsAny<Expression<Func<AppointmentRequest,bool>>>())).ReturnsAsync(Array.Empty<AppointmentRequest>());
        service = new(appointments.Object, patients.Object, doctors.Object);
    }
    private static DateTime Workday()
    {
        var date = DateTime.Today.AddDays(1).AddHours(10);
        while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) date = date.AddDays(1);
        return date;
    }
    private static CreateAppointmentDto Request(DateTime time) => new() { PatientId = 1, DoctorId = 2, AppointmentDateTime = time };
    [Fact] public async Task FreeSlot_CreatesNewAppointment()
    {
        var result = await service.CreateAsync(Request(Workday()));
        Assert.Equal((int)AppointmentStatus.New, result.Status);
        appointments.Verify(x => x.AddAsync(It.IsAny<AppointmentRequest>()), Times.Once());
    }
    [Fact] public async Task PastDate_IsRejected() => await Assert.ThrowsAsync<Exception>(() => service.CreateAsync(Request(DateTime.Now.AddDays(-1))));
    [Fact] public async Task InvalidSlot_IsRejected() => await Assert.ThrowsAsync<Exception>(() => service.CreateAsync(Request(Workday().AddMinutes(15))));
    [Theory]
    [InlineData(2, 99, AppointmentStatus.Confirmed, false)]
    [InlineData(99, 1, AppointmentStatus.New, false)]
    [InlineData(2, 1, AppointmentStatus.Cancelled, true)]
    public async Task SlotConflict_IsChecked(long doctor, long patient, AppointmentStatus status, bool allowed)
    {
        var time = Workday();
        var existing = new AppointmentRequest { DoctorId = doctor, PatientId = patient, Status = status, AppointmentDateTime = time };
        appointments.Setup(x => x.FindAsync(It.IsAny<Expression<Func<AppointmentRequest,bool>>>())).ReturnsAsync((Expression<Func<AppointmentRequest,bool>> predicate) => new[] { existing }.Where(predicate.Compile()));
        if (allowed) await service.CreateAsync(Request(time));
        else await Assert.ThrowsAsync<Exception>(() => service.CreateAsync(Request(time)));
        appointments.Verify(x => x.AddAsync(It.IsAny<AppointmentRequest>()), allowed ? Times.Once() : Times.Never());
    }
    [Theory]
    [InlineData(AppointmentStatus.New, AppointmentStatus.Confirmed, true)]
    [InlineData(AppointmentStatus.Confirmed, AppointmentStatus.Cancelled, true)]
    [InlineData(AppointmentStatus.Completed, AppointmentStatus.New, false)]
    [InlineData(AppointmentStatus.Confirmed, AppointmentStatus.Completed, false)]
    public async Task StatusTransitions_AreChecked(AppointmentStatus before, AppointmentStatus after, bool allowed)
    {
        var entity = new AppointmentRequest { Id = 1, Status = before };
        appointments.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(entity);
        if (allowed) await service.UpdateStatusAsync(1, (int)after);
        else await Assert.ThrowsAsync<Exception>(() => service.UpdateStatusAsync(1, (int)after));
        Assert.Equal(allowed ? after : before, entity.Status);
    }
}
