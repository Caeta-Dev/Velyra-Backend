using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Velyra.Application.DTOs;
using Velyra.Domain.Entities;
using Velyra.Domain.Exceptions;
using Velyra.Domain.Interfaces;
using Velyra.Domain.Repositories;
using Velyra.Shared.Validation;

namespace Velyra.Application.Services;

public class AlunoService : IAlunoService
{
    private readonly IAlunoRepository _alunoRepository;
    private readonly IPlanoRepository _planoRepository;
    private readonly ITenantProvider _tenantProvider;

    public AlunoService(
        IAlunoRepository alunoRepository,
        IPlanoRepository planoRepository,
        ITenantProvider tenantProvider)
    {
        _alunoRepository = alunoRepository ?? throw new ArgumentNullException(nameof(alunoRepository));
        _planoRepository = planoRepository ?? throw new ArgumentNullException(nameof(planoRepository));
        _tenantProvider = tenantProvider ?? throw new ArgumentNullException(nameof(tenantProvider));
    }

    public async Task<PagedResultDto<AlunoDto>> GetAlunosAsync(AlunoFilterDto filter, PageParamsDto pageParams)
    {
        var (items, totalCount) = await _alunoRepository.GetPagedAsync(
            filter.Nome,
            filter.Email,
            filter.CPF,
            filter.Ativo,
            pageParams.PageNumber,
            pageParams.PageSize);

        var dtos = items.Select(a => MapToDto(a));

        return new PagedResultDto<AlunoDto>(dtos, totalCount, pageParams.PageNumber, pageParams.PageSize);
    }

    public async Task<AlunoDto> CreateAlunoAsync(CreateAlunoDto dto)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        // 1. Validar CPF
        if (!CpfValidator.IsValid(dto.CPF))
            throw new ArgumentException("O CPF informado é inválido.");

        // 2. Verificar se CPF é único no Tenant
        var cpfExists = await _alunoRepository.ExistsByCpfAsync(dto.CPF);
        if (cpfExists)
            throw new CpfDuplicateException("O CPF informado já está cadastrado para este Tenant.");

        // 3. Verificar se o PlanoId existe se fornecido
        if (dto.PlanoId.HasValue)
        {
            var plano = await _planoRepository.GetByIdAsync(dto.PlanoId.Value);
            if (plano == null)
                throw new KeyNotFoundException("O plano informado não existe.");
        }

        // 4. Obter Tenant
        var tenantId = _tenantProvider.GetTenantId();

        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Nome = dto.Nome,
            Email = dto.Email,
            CPF = dto.CPF,
            DataNascimento = dto.DataNascimento,
            Ativo = true,
            DataCadastro = DateTime.UtcNow,
            PlanoId = dto.PlanoId
        };

        await _alunoRepository.AddAsync(aluno);
        await _alunoRepository.SaveChangesAsync();

        return MapToDto(aluno);
    }

    public async Task<AlunoDto> GetAlunoByIdAsync(Guid id)
    {
        var aluno = await _alunoRepository.GetByIdAsync(id);
        if (aluno is null)
            throw new KeyNotFoundException("O aluno informado não foi encontrado neste Tenant.");

        return MapToDto(aluno);
    }

    public async Task UpdateAlunoAsync(Guid id, UpdateAlunoDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (!CpfValidator.IsValid(dto.CPF))
            throw new ArgumentException("O CPF informado é inválido.");

        var aluno = await _alunoRepository.GetByIdAsync(id);
        if (aluno is null)
            throw new KeyNotFoundException("O aluno informado não foi encontrado neste Tenant.");

        var normalizedCpf = new string(dto.CPF.Where(char.IsDigit).ToArray());
        var currentCpf = new string(aluno.CPF.Where(char.IsDigit).ToArray());
        if (!string.Equals(normalizedCpf, currentCpf, StringComparison.Ordinal) &&
            await _alunoRepository.ExistsByCpfAsync(normalizedCpf))
            throw new CpfDuplicateException("O CPF informado já está cadastrado para este Tenant.");

        if (dto.PlanoId.HasValue && await _planoRepository.GetByIdAsync(dto.PlanoId.Value) is null)
            throw new KeyNotFoundException("O plano informado não existe neste Tenant.");

        aluno.Nome = dto.Nome;
        aluno.Email = dto.Email;
        aluno.CPF = normalizedCpf;
        aluno.DataNascimento = dto.DataNascimento;
        aluno.PlanoId = dto.PlanoId;
        _alunoRepository.Update(aluno);
        await _alunoRepository.SaveChangesAsync();
    }

    public async Task<bool> UpdateStatusAsync(Guid id, string status)
    {
        if (string.IsNullOrWhiteSpace(status))
            throw new ArgumentException("O status é obrigatório.");

        bool ativoValue;
        if (status.Equals("Ativo", StringComparison.OrdinalIgnoreCase))
        {
            ativoValue = true;
        }
        else if (status.Equals("Inativo", StringComparison.OrdinalIgnoreCase))
        {
            ativoValue = false;
        }
        else
        {
            throw new ArgumentException("Status inválido. Permitidos: 'Ativo' ou 'Inativo'.");
        }

        var aluno = await _alunoRepository.GetByIdAsync(id);
        if (aluno == null)
            throw new KeyNotFoundException("O aluno informado não foi encontrado neste Tenant.");

        aluno.Ativo = ativoValue;
        _alunoRepository.Update(aluno);
        await _alunoRepository.SaveChangesAsync();

        return true;
    }

    private static AlunoDto MapToDto(Aluno aluno)
    {
        return new AlunoDto
        {
            Id = aluno.Id,
            TenantId = aluno.TenantId,
            Nome = aluno.Nome,
            Email = aluno.Email,
            CPF = aluno.CPF,
            DataNascimento = aluno.DataNascimento,
            Ativo = aluno.Ativo,
            DataCadastro = aluno.DataCadastro,
            PlanoId = aluno.PlanoId
        };
    }
}
