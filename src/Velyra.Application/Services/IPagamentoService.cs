using Velyra.Application.DTOs;

namespace Velyra.Application.Services;

public interface IPagamentoService
{
    Task<IEnumerable<PagamentoDto>> GetAllAsync();
    Task<PagamentoDto> GetByIdAsync(Guid id);
    Task<PagamentoDto> CreateAsync(CreatePagamentoDto dto);
    Task<PagamentoDto> BaixarAsync(Guid id, BaixaPagamentoDto dto);
    Task<IEnumerable<PagamentoDto>> GetInadimplentesAsync();
}