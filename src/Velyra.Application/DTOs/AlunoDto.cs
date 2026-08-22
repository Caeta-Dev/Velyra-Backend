using System;

namespace Velyra.Application.DTOs;

public class AlunoDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string CPF { get; set; } = string.Empty;
    public DateOnly DataNascimento { get; set; }
    public bool Ativo { get; set; }
    public DateTime DataCadastro { get; set; }
    public Guid? PlanoId { get; set; }
}
