namespace Velyra.Domain.Entities;

public class Tenant
{
    private string _slug = string.Empty;

    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Slug
    {
        get => _slug;
        set => _slug = value?.ToLowerInvariant() ?? string.Empty;
    }
}
