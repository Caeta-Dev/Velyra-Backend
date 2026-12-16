using System.ComponentModel.DataAnnotations;

namespace Velyra.Application.DTOs;

public class BaixaPagamentoDto
{
    [Required(ErrorMessage = "O método de pagamento é obrigatório.")]
    [StringLength(50)]
    public string MetodoPagamento { get; set; } = string.Empty;

    public DateTime? DataPagamento { get; set; }

    [StringLength(100)]
    public string? Acompanhamento { get; set; }
}