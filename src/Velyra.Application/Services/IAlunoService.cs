using System;
using System.Threading.Tasks;
using Velyra.Application.DTOs;

namespace Velyra.Application.Services;

public interface IAlunoService
{
    Task<PagedResultDto<AlunoDto>> GetAlunosAsync(AlunoFilterDto filter, PageParamsDto pageParams);
    Task<AlunoDto> CreateAlunoAsync(CreateAlunoDto dto);
    Task<AlunoDto> GetAlunoByIdAsync(Guid id);
    Task UpdateAlunoAsync(Guid id, UpdateAlunoDto dto);
    Task<bool> UpdateStatusAsync(Guid id, string status);
}
