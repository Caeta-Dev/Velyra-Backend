namespace Velyra.Domain.Entities;

public class Pagamento
{
    public Guid Id { get; set; }
    public Guid AlunoId { get; set; }
    public decimal Valor { get; set; }
    public DateTime DataPagamento { get; set; }
    public string Status { get; set; } = string.Empty; // ex: Pendente, Pago, Cancelado
    public string MetodoPagamento { get; set; } = string.Empty; // ex: Cartao, Pix, Boleto

    // Propriedade de Navegação
    public Aluno? Aluno { get; set; }
}
