namespace Velyra.Domain.Entities;

public class Pagamento
{
    public Guid Id { get; set; }
    public Guid AlunoId { get; set; }
    public decimal Valor { get; set; }
    public DateTime DataVencimento { get; set; }
    public DateTime DataRegistro { get; set; }
    public DateTime? DataPagamento { get; set; }
    public string Status { get; set; } = StatusPagamento.Pendente;
    public string? MetodoPagamento { get; set; }
    public string? Acompanhamento { get; set; }

    public Aluno? Aluno { get; set; }
}