using HospitalIS.Application.DTOs.Specializations;
using HospitalIS.Domain.Entities;
using HospitalIS.Infrastructure.Repositories;
using HospitalIS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HospitalIS.Application.Services.Specializations;

public interface ISpecializationService
{
    Task<IEnumerable<SpecializationDto>> GetAllAsync();
    Task<SpecializationDto?> GetByIdAsync(long id);
    Task<SpecializationDto> CreateAsync(CreateSpecializationDto dto);
    Task<SpecializationDto> UpdateAsync(long id, CreateSpecializationDto dto);
    Task<IReadOnlyList<CreateSpecializationDto>> DeleteAsync(long[] ids);
    Task<Dictionary<long, int>> GetDoctorCountsAsync();
}

public class SpecializationService(IRepository<Specialization> repository, HospitalDbContext db) : ISpecializationService
{
    private readonly IRepository<Specialization> _repository = repository;

    public Task<Dictionary<long, int>> GetDoctorCountsAsync() => db.Doctors
        .GroupBy(d => d.SpecializationId)
        .ToDictionaryAsync(g => g.Key, g => g.Count());

    private static SpecializationDto Map(Specialization s) => new() { Id = s.Id, Name = s.Name, Description = s.Description };

    public async Task<IEnumerable<SpecializationDto>> GetAllAsync()
        => (await _repository.GetAllAsync()).Select(Map);

    public async Task<SpecializationDto?> GetByIdAsync(long id)
    {
        var s = await _repository.GetByIdAsync(id);
        return s == null ? null : Map(s);
    }

    public async Task<SpecializationDto> CreateAsync(CreateSpecializationDto dto)
    {
        var s = new Specialization { Name = dto.Name, Description = dto.Description ?? "" };
        await _repository.AddAsync(s);
        await _repository.SaveChangesAsync();
        return Map(s);
    }

    public async Task<SpecializationDto> UpdateAsync(long id, CreateSpecializationDto dto)
    {
        var s = await _repository.GetByIdAsync(id) ?? throw new Exception("Специальность не найдена");
        s.Name = dto.Name; s.Description = dto.Description ?? "";
        await _repository.UpdateAsync(s);
        await _repository.SaveChangesAsync();
        return Map(s);
    }

    public async Task<IReadOnlyList<CreateSpecializationDto>> DeleteAsync(long[] ids)
    {
        if (await db.Doctors.AnyAsync(d => ids.Contains(d.SpecializationId)))
            throw new InvalidOperationException("Сначала переведите врачей на другую специальность.");

        var specializations = await _repository.FindAsync(s => ids.Contains(s.Id));
        var captured = new List<CreateSpecializationDto>();
        foreach (var s in specializations)
        {
            captured.Add(new CreateSpecializationDto { Name = s.Name, Description = s.Description });
            await _repository.DeleteAsync(s);
        }

        try
        {
            await _repository.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("Не удалось удалить специальности. Обновите список и проверьте, назначены ли на них врачи.", ex);
        }
        return captured;
    }
}
