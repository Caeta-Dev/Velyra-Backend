using Velyra.Application.DTOs;
using Velyra.Domain.Entities;
using Velyra.Domain.Repositories;
using Velyra.Domain.Interfaces;

namespace Velyra.Application.Services;

public class PlanoService : IPlanoService
{
    private readonly IPlanoRepository _planoRepository;
    private readonly ITenantProvider _tenantProvider;

public PlanoService(
    IPlanoRepository planoRepository,
    ITenantProvider tenantProvider)
{
    _planoRepository = planoRepository
        ?? throw new ArgumentNullException(nameof(planoRepository));

    _tenantProvider = tenantProvider
        ?? throw new ArgumentNullException(nameof(tenantProvider));
}

    public async Task<IEnumerable<PlanoDto>> GetAllAsync()
    {
        var planos = await _planoRepository.GetAllAsync();

        return planos.Select(MapToDto);
    }

    public async Task<PlanoDto> GetByIdAsync(Guid id)
    {
        var plano = await _planoRepository.GetByIdAsync(id);

        if (plano is null)
            throw new KeyNotFoundException("O plano informado não foi encontrado.");

        return MapToDto(plano);
    }

    public async Task<PlanoDto> CreateAsync(CreatePlanoDto dto)
    {
        if (dto is null)
            throw new ArgumentNullException(nameof(dto));

        if (dto.Valor <= 0)
            throw new ArgumentException("O valor do plano deve ser maior que zero.", nameof(dto.Valor));

        var tenantId = _tenantProvider.GetTenantId();

        var plano = new Plano
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Nome = dto.Nome,
            Descricao = dto.Descricao,
            Valor = dto.Valor,
            DuracaoMeses = dto.DuracaoMeses,
            Ativo = true
        };

        await _planoRepository.AddAsync(plano);
        await _planoRepository.SaveChangesAsync();

        return MapToDto(plano);
    }

    public async Task UpdateAsync(Guid id, UpdatePlanoDto dto)
    {
        if (dto is null)
            throw new ArgumentNullException(nameof(dto));

        if (dto.Valor <= 0)
            throw new ArgumentException("O valor do plano deve ser maior que zero.", nameof(dto.Valor));

        var plano = await _planoRepository.GetByIdAsync(id);

        if (plano is null)
            throw new KeyNotFoundException("O plano informado não foi encontrado.");

        plano.Nome = dto.Nome;
        plano.Descricao = dto.Descricao;
        plano.Valor = dto.Valor;
        plano.DuracaoMeses = dto.DuracaoMeses;
        plano.Ativo = dto.Ativo;

        _planoRepository.Update(plano);
        await _planoRepository.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var plano = await _planoRepository.GetByIdAsync(id);

        if (plano is null)
            throw new KeyNotFoundException("O plano informado não foi encontrado.");

        _planoRepository.Delete(plano);
        await _planoRepository.SaveChangesAsync();
    }

    private static PlanoDto MapToDto(Plano plano)
    {
        return new PlanoDto
        {
            Id = plano.Id,
            Nome = plano.Nome,
            Descricao = plano.Descricao,
            Valor = plano.Valor,
            DuracaoMeses = plano.DuracaoMeses,
            Ativo = plano.Ativo
        };
    }
}