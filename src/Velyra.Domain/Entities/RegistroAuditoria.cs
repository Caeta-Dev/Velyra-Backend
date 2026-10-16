using Velyra.Domain.Enums;

namespace Velyra.Domain.Entities;

public class RegistroAuditoria
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid? UsuarioId { get; set; }
    public TipoEventoAuditoria TipoEvento { get; set; }
    public bool Sucesso { get; set; }
    public DateTime OcorridoEm { get; set; } = DateTime.UtcNow;
    public string? Recurso { get; set; }
    public Guid? EntidadeId { get; set; }
    public string? OrigemHash { get; set; }
    public string? CorrelacaoId { get; set; }
}