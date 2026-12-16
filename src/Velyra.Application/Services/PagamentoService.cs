using Velyra.Application.DTOs;
using Velyra.Domain.Entities;
using Velyra.Domain.Exceptions;
using Velyra.Domain.Repositories;

namespace Velyra.Application.Services;

public class PagamentoService : IPagamentoService
{
    private readonly IPagamentoRepository _pagamentoRepository;
    private readonly IAlunoRepository _alunoRepository;

    public PagamentoService(
        IPagamentoRepository pagamentoRepository,
        IAlunoRepository alunoRepository)
    {
        _pagamentoRepository = pagamentoRepository
            ?? throw new ArgumentNullException(nameof(pagamentoRepository));

        _alunoRepository = alunoRepository
            ?? throw new ArgumentNullException(nameof(alunoRepository));
    }

    public async Task<IEnumerable<PagamentoDto>> GetAllAsync()
    {
        var pagamentos = await _pagamentoRepository.GetAllAsync();
        return pagamentos.Select(MapToDto);
    }

    public async Task<PagamentoDto> GetByIdAsync(Guid id)
    {
        var pagamento = await _pagamentoRepository.GetByIdAsync(id);

        if (pagamento is null)
            throw new KeyNotFoundException(
                "O pagamento informado não foi encontrado neste Tenant.");

        return MapToDto(pagamento);
    }

    public async Task<PagamentoDto> CreateAsync(CreatePagamentoDto dto)
    {
        if (dto is null)
            throw new ArgumentNullException(nameof(dto));

        if (dto.AlunoId == Guid.Empty)
            throw new ArgumentException("O aluno é obrigatório.", nameof(dto.AlunoId));

        if (dto.Valor <= 0)
            throw new ArgumentException(
                "O valor do pagamento deve ser maior que zero.",
                nameof(dto.Valor));

        if (dto.DataVencimento == default)
            throw new ArgumentException(
                "A data de vencimento é obrigatória.",
                nameof(dto.DataVencimento));

        var aluno = await _alunoRepository.GetByIdAsync(dto.AlunoId);

        if (aluno is null)
            throw new KeyNotFoundException(
                "O aluno informado não foi encontrado neste Tenant.");

        var pagamento = new Pagamento
        {
            Id = Guid.NewGuid(),
            AlunoId = aluno.Id,
            Aluno = aluno,
            Valor = dto.Valor,
            DataVencimento = NormalizeToUtc(dto.DataVencimento).Date,
            DataRegistro = DateTime.UtcNow,
            Status = StatusPagamento.Pendente,
            Acompanhamento = NormalizeOptional(dto.Acompanhamento)
        };

        await _pagamentoRepository.AddAsync(pagamento);
        await _pagamentoRepository.SaveChangesAsync();

        return MapToDto(pagamento);
    }

    public async Task<PagamentoDto> BaixarAsync(
        Guid id,
        BaixaPagamentoDto dto)
    {
        if (dto is null)
            throw new ArgumentNullException(nameof(dto));

        if (string.IsNullOrWhiteSpace(dto.MetodoPagamento))
            throw new ArgumentException(
                "O método de pagamento é obrigatório.",
                nameof(dto.MetodoPagamento));

        var pagamento = await _pagamentoRepository.GetByIdAsync(id);

        if (pagamento is null)
            throw new KeyNotFoundException(
                "O pagamento informado não foi encontrado neste Tenant.");

        if (pagamento.Status == StatusPagamento.Pago)
            throw new PagamentoJaPagoException();

        if (pagamento.Status != StatusPagamento.Pendente)
            throw new InvalidOperationException(
                "Apenas pagamentos pendentes podem ser baixados.");

        pagamento.Status = StatusPagamento.Pago;
        pagamento.MetodoPagamento = dto.MetodoPagamento.Trim();
        pagamento.DataPagamento = dto.DataPagamento.HasValue
            ? NormalizeToUtc(dto.DataPagamento.Value)
            : DateTime.UtcNow;

        if (dto.Acompanhamento is not null)
            pagamento.Acompanhamento =
                NormalizeOptional(dto.Acompanhamento);

        if (!await _pagamentoRepository.TryBaixarAsync(pagamento))
            throw new PagamentoJaPagoException();

        return MapToDto(pagamento);
    }

    public async Task<IEnumerable<PagamentoDto>> GetInadimplentesAsync()
    {
        var pagamentos = await _pagamentoRepository
            .GetInadimplentesAsync(DateTime.UtcNow.Date);

        return pagamentos.Select(MapToDto);
    }

    private static PagamentoDto MapToDto(Pagamento pagamento)
    {
        return new PagamentoDto
        {
            Id = pagamento.Id,
            AlunoId = pagamento.AlunoId,
            AlunoNome = pagamento.Aluno?.Nome ?? string.Empty,
            Valor = pagamento.Valor,
            DataVencimento = pagamento.DataVencimento,
            DataRegistro = pagamento.DataRegistro,
            DataPagamento = pagamento.DataPagamento,
            Status = pagamento.Status == StatusPagamento.Pendente
                && pagamento.DataVencimento.Date < DateTime.UtcNow.Date
                    ? StatusPagamento.Atrasado
                    : pagamento.Status,
            MetodoPagamento = pagamento.MetodoPagamento,
            Acompanhamento = pagamento.Acompanhamento
        };
    }

    private static DateTime NormalizeToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}