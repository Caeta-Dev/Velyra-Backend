using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Velyra.Api.Security;
using Velyra.Domain.Entities;

namespace Velyra.ApiTests;

public class JwtTokenServiceTests
{
    private readonly JwtSettings _settings = new(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "Velyra.Tests",
            ["Jwt:Audience"] = "Velyra.Tests.Api",
            ["Jwt:SigningKey"] = "velyra-tests-signing-key-with-at-least-32-bytes",
            ["Jwt:AccessTokenMinutes"] = "7",
            ["Jwt:RefreshTokenDays"] = "3"
        }).Build());

    private JwtTokenService CreateService() => new(_settings);

    [Fact]
    public void GenerateAccessToken_ShouldGenerateJwtWithExpectedClaims()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), TenantId = Guid.NewGuid() };
        var before = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var (token, expiresAt) = CreateService().GenerateAccessToken(usuario);

        token.Should().NotBeNullOrWhiteSpace();
        expiresAt.Should().BeAfter(DateTime.UtcNow);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        jwt.Issuer.Should().Be(_settings.Issuer);
        jwt.Audiences.Should().ContainSingle().Which.Should().Be(_settings.Audience);
        jwt.Header.Alg.Should().Be(SecurityAlgorithms.HmacSha256);
        jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub)
            .Value.Should().Be(usuario.Id.ToString());
        jwt.Claims.Single(c => c.Type == "tenant_id")
            .Value.Should().Be(usuario.TenantId.ToString());
        Guid.TryParse(jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Jti).Value, out var jti)
            .Should().BeTrue();
        jti.Should().NotBe(Guid.Empty);
        var issuedAt = long.Parse(jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Iat).Value);
        issuedAt.Should().BeInRange(before, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        jwt.ValidFrom.Should().Be(DateTimeOffset.FromUnixTimeSeconds(issuedAt).UtcDateTime);
    }

    [Fact]
    public void GenerateAccessToken_ShouldUseConfiguredExpiration()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), TenantId = Guid.NewGuid() };
        var before = DateTime.UtcNow.Add(_settings.AccessTokenLifetime);

        var (token, expiresAt) = CreateService().GenerateAccessToken(usuario);

        var after = DateTime.UtcNow.Add(_settings.AccessTokenLifetime);
        expiresAt.Kind.Should().Be(DateTimeKind.Utc);
        expiresAt.Should().BeOnOrAfter(before);
        expiresAt.Should().BeOnOrBefore(after);
        var expectedExpiration = DateTimeOffset.FromUnixTimeSeconds(
            new DateTimeOffset(expiresAt).ToUnixTimeSeconds()).UtcDateTime;
        new JwtSecurityTokenHandler().ReadJwtToken(token).ValidTo.Should().Be(expectedExpiration);
    }

    [Fact]
    public void GenerateRefreshToken_ShouldGenerateDifferentTokens()
    {
        var service = CreateService();

        var (firstToken, _) = service.GenerateRefreshToken();
        var (secondToken, _) = service.GenerateRefreshToken();

        firstToken.Should().NotBeNullOrWhiteSpace();
        secondToken.Should().NotBeNullOrWhiteSpace();
        firstToken.Should().NotBe(secondToken);
        Convert.FromBase64String(firstToken).Should().HaveCount(64);
        Convert.FromBase64String(secondToken).Should().HaveCount(64);
    }

    [Fact]
    public void GenerateRefreshToken_ShouldUseConfiguredExpiration()
    {
        var before = DateTime.UtcNow.Add(_settings.RefreshTokenLifetime);

        var (_, expiresAt) = CreateService().GenerateRefreshToken();

        var after = DateTime.UtcNow.Add(_settings.RefreshTokenLifetime);
        expiresAt.Kind.Should().Be(DateTimeKind.Utc);
        expiresAt.Should().BeOnOrAfter(before);
        expiresAt.Should().BeOnOrBefore(after);
    }

    [Fact]
    public void HashRefreshToken_WithSameToken_ShouldGenerateSameHash()
    {
        var service = CreateService();
        const string refreshToken = "refresh-token-de-teste";

        var firstHash = service.HashRefreshToken(refreshToken);
        var secondHash = service.HashRefreshToken(refreshToken);

        firstHash.Should().NotBeNullOrWhiteSpace();
        firstHash.Should().Be(secondHash);
        firstHash.Should().NotBe(refreshToken);
        firstHash.Should().HaveLength(64);
        firstHash.Should().MatchRegex("^[0-9A-F]{64}$");
    }

    [Fact]
    public void HashRefreshToken_WithDifferentTokens_ShouldGenerateDifferentHashes()
    {
        var service = CreateService();

        var firstHash = service.HashRefreshToken("refresh-token-1");
        var secondHash = service.HashRefreshToken("refresh-token-2");

        firstHash.Should().NotBe(secondHash);
    }

    [Fact]
    public void GenerateAccessToken_ShouldGenerateValidSignedToken()
    {
        var usuario = new Usuario { Id = Guid.NewGuid(), TenantId = Guid.NewGuid() };
        var (token, _) = CreateService().GenerateAccessToken(usuario);
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _settings.Issuer,
            ValidateAudience = true,
            ValidAudience = _settings.Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(_settings.SigningKey),
            ClockSkew = TimeSpan.Zero,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        };
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };

        var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);

        validatedToken.Should().BeOfType<JwtSecurityToken>();
        principal.Identity!.IsAuthenticated.Should().BeTrue();
        principal.FindAll(JwtRegisteredClaimNames.Sub).Should().ContainSingle()
            .Which.Value.Should().Be(usuario.Id.ToString());
        principal.FindAll("tenant_id").Should().ContainSingle()
            .Which.Value.Should().Be(usuario.TenantId.ToString());
    }
}
