using System.Linq.Expressions;
using HospitalIS.Application.DTOs.Auth;
using HospitalIS.Application.Services.Auth;
using HospitalIS.Domain.Entities;
using HospitalIS.Infrastructure.Repositories;
using Moq;
using Xunit;
namespace HospitalIS.Tests;
public class AuthServiceTests
{
    [Fact] public void PasswordHash_VerifiesOnlyCorrectPassword()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hash("test-password");
        Assert.NotEqual("test-password", hash);
        Assert.True(hasher.Verify("test-password", hash));
        Assert.False(hasher.Verify("wrong-password", hash));
        Assert.NotEqual(hash, hasher.Hash("test-password"));
    }
    [Theory]
    [InlineData("Doctor", "test-password")]
    [InlineData("Admin", "test-password")]
    [InlineData("Patient", "short")]
    public async Task InvalidRegistration_IsRejected(string role, string password)
    {
        var users = new Mock<IRepository<User>>();
        users.Setup(x => x.FindAsync(It.IsAny<Expression<Func<User,bool>>>())).ReturnsAsync(Array.Empty<User>());
        var service = new AuthService(users.Object, new PasswordHasher());
        await Assert.ThrowsAsync<Exception>(() => service.RegisterAsync(new RegisterDto { Login = "testuser", Role = role, Password = password, BirthDate = new DateTime(2000,1,1), PolicyNumber = "123" }));
        users.Verify(x => x.AddAsync(It.IsAny<User>()), Times.Never());
    }
}
