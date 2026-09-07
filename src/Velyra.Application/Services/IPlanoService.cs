using Velyra.Application.DTOs;

namespace Velyra.Application.Services;

public interface IPlanoService
{
    Task<IEnumerable<PlanoDto>> GetAllAsync();
    Task<PlanoDto> GetByIdAsync(Guid id);
    Task<PlanoDto> CreateAsync(CreatePlanoDto dto);
    Task UpdateAsync(Guid id, UpdatePlanoDto dto);
    Task DeleteAsync(Guid id);
}