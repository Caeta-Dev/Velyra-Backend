using System.Text;

namespace Velyra.Api.Security;

public sealed class JwtSettings
{
    public string Issuer { get; }
    public string Audience { get; }
    public byte[] SigningKey { get; }
    public TimeSpan AccessTokenLifetime { get; }
    public TimeSpan RefreshTokenLifetime { get; }

    public JwtSettings(IConfiguration configuration)
    {
        Issuer = configuration["Jwt:Issuer"] ?? string.Empty;
        Audience = configuration["Jwt:Audience"] ?? string.Empty;
        SigningKey = Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"] ?? string.Empty);

        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience) || SigningKey.Length < 32)
            throw new InvalidOperationException("A configuração JWT exige issuer, audience e chave de assinatura com pelo menos 32 bytes.");

        if (!int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var accessMinutes) || accessMinutes <= 0 ||
            !int.TryParse(configuration["Jwt:RefreshTokenDays"], out var refreshDays) || refreshDays <= 0)
            throw new InvalidOperationException("A configuração JWT exige durações positivas para os tokens.");

        AccessTokenLifetime = TimeSpan.FromMinutes(accessMinutes);
        RefreshTokenLifetime = TimeSpan.FromDays(refreshDays);
    }
}
