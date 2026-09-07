namespace Velyra.Application.DTOs;

public class UpdatePlanoDto
{
    public string Nome { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public int DuracaoMeses { get; set; }
    public bool Ativo { get; set; }
}