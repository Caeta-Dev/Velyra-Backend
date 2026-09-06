namespace Velyra.Domain.Entities;

public class Plano
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }

    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public int DuracaoMeses { get; set; }
    public bool Ativo { get; set; } = true;
}