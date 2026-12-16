namespace Velyra.Application.DTOs;

public class PagamentoDto
{
    public Guid Id { get; set; }
    public Guid AlunoId { get; set; }
    public string AlunoNome { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public DateTime DataVencimento { get; set; }
    public DateTime DataRegistro { get; set; }
    public DateTime? DataPagamento { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? MetodoPagamento { get; set; }
    public string? Acompanhamento { get; set; }
}