namespace Velyra.Domain.Entities;

public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
    public DateTime ExpiraEm { get; set; }
    public DateTime? RevogadoEm { get; set; }
    public string? SubstituidoPorTokenHash { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public bool EstaAtivo => RevogadoEm is null && ExpiraEm > DateTime.UtcNow;
}