using System.ComponentModel.DataAnnotations;

namespace Velyra.Application.DTOs;

public class CreatePagamentoDto
{
    public Guid AlunoId { get; set; }

    public decimal Valor { get; set; }

    public DateTime DataVencimento { get; set; }

    [StringLength(100)]
    public string? Acompanhamento { get; set; }
}