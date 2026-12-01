using HospitalIS.Application.DTOs.Auth;
using HospitalIS.Infrastructure.Repositories;
using UserEntity = HospitalIS.Domain.Entities.User;
using PatientEntity = HospitalIS.Domain.Entities.Patient;
using DoctorEntity = HospitalIS.Domain.Entities.Doctor;

namespace HospitalIS.Application.Services.Auth;

public interface IAuthService
{
    Task<AuthUser> RegisterAsync(RegisterDto dto);
    Task<AuthUser?> LoginAsync(string login, string password);
}

public class AuthService : IAuthService
{
    private readonly IRepository<UserEntity> _users;
    private readonly IPasswordHasher _hasher;

    public AuthService(IRepository<UserEntity> users, IPasswordHasher hasher)
    {
        _users = users;
        _hasher = hasher;
    }

    public async Task<AuthUser> RegisterAsync(RegisterDto dto)
    {
        var login = dto.Login.Trim().ToLowerInvariant();
        if ((await _users.FindAsync(u => u.Login == login)).Any())
            throw new Exception("Этот логин уже занят");

        if (dto.Role != "Patient")
            throw new Exception("Недопустимая роль");

        if (login.Length < 3 || dto.Password.Length < 8)
            throw new Exception("Логин от 3 символов, пароль от 8 символов");
        if (dto.BirthDate is null || dto.BirthDate.Value.Date > DateTime.Today)
            throw new Exception("Укажите корректную дату рождения");
        if (string.IsNullOrWhiteSpace(dto.PolicyNumber)) throw new Exception("Укажите номер полиса");
        UserEntity user = new PatientEntity
        {
            BirthDate = dto.BirthDate.Value,
            PolicyNumber = dto.PolicyNumber!,
            Email = dto.Email ?? ""
        };
        user.Login = login;
        user.PasswordHash = _hasher.Hash(dto.Password);
        user.Role = dto.Role;
        user.LastName = dto.LastName;
        user.FirstName = dto.FirstName;
        user.MiddleName = dto.MiddleName;
        user.Phone = dto.Phone;
        user.IsActive = true;
        user.RegistrationDate = DateTime.Now;

        await _users.AddAsync(user);
        await _users.SaveChangesAsync();
        return ToAuthUser(user);
    }

    public async Task<AuthUser?> LoginAsync(string login, string password)
    {
        login = login.Trim().ToLowerInvariant();
        var user = (await _users.FindAsync(u => u.Login == login)).FirstOrDefault();
        if (user == null || !user.IsActive) return null;
        if (!_hasher.Verify(password, user.PasswordHash)) return null;
        return ToAuthUser(user);
    }

    private static AuthUser ToAuthUser(UserEntity u)
        => new(u.Id, u.Login, u.Role, $"{u.LastName} {u.FirstName} {u.MiddleName}".Trim());
}