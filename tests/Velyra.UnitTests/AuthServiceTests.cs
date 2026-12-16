using FluentAssertions;
using NSubstitute;
using Velyra.Application.DTOs.Auth;
using Velyra.Application.Interfaces;
using Velyra.Application.Services;
using Velyra.Domain.Entities;
using Velyra.Domain.Exceptions;
using Velyra.Domain.Repositories;
using Xunit;

namespace Velyra.UnitTests;

public class AuthServiceTests
{
    private readonly IUsuarioRepository _usuarioRepositoryMock;
    private readonly IPasswordHasher _passwordHasherMock;
    private readonly ITokenService _tokenServiceMock;
    private readonly ILoginTenantResolver _tenantResolverMock;

    public AuthServiceTests()
    {
        _usuarioRepositoryMock = Substitute.For<IUsuarioRepository>();
        _passwordHasherMock = Substitute.For<IPasswordHasher>();
        _tokenServiceMock = Substitute.For<ITokenService>();
        _tenantResolverMock = Substitute.For<ILoginTenantResolver>();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnTokens()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "usuario@velyra.test",
            Senha = "senha-valida"
        };

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Nome = "Usuario Teste",
            Email = request.Email,
            SenhaHash = "hash-salvo",
            Ativo = true
        };

        _tenantResolverMock.ResolveTenantIdAsync().Returns(usuario.TenantId);

        var expiresAt = DateTime.UtcNow.AddMinutes(15);

        var refreshExpiresAt = DateTime.UtcNow.AddDays(7);

        _usuarioRepositoryMock
            .GetByEmailAsync(usuario.TenantId, request.Email)
            .Returns(usuario);

        _passwordHasherMock
            .Verify(request.Senha, usuario.SenhaHash)
            .Returns(true);

        _tokenServiceMock
            .GenerateAccessToken(usuario)
            .Returns(("access-token", expiresAt));

        _tokenServiceMock
            .GenerateRefreshToken()
            .Returns(("refresh-token", refreshExpiresAt));

        _tokenServiceMock
            .HashRefreshToken("refresh-token")
            .Returns("refresh-token-hash");

        var authService = new AuthService(
            _usuarioRepositoryMock,
            _passwordHasherMock,
            _tokenServiceMock,
            _tenantResolverMock);

        // Act
        var result = await authService.LoginAsync(request);

        // Assert
        result.AccessToken.Should().Be("access-token");
        result.RefreshToken.Should().Be("refresh-token");
        result.ExpiresAt.Should().Be(expiresAt);

        usuario.RefreshTokens.Should().ContainSingle();
        usuario.RefreshTokens.Single().TokenHash.Should().Be("refresh-token-hash");

        await _usuarioRepositoryMock.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ShouldThrowInvalidCredentialsException()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "usuario@velyra.test",
            Senha = "senha-errada"
        };

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Email = request.Email,
            SenhaHash = "hash-salvo",
            Ativo = true
        };

        _tenantResolverMock.ResolveTenantIdAsync().Returns(usuario.TenantId);

        _usuarioRepositoryMock
            .GetByEmailAsync(usuario.TenantId, request.Email)
            .Returns(usuario);

        _passwordHasherMock
            .Verify(request.Senha, usuario.SenhaHash)
            .Returns(false);

        var authService = new AuthService(
            _usuarioRepositoryMock,
            _passwordHasherMock,
            _tokenServiceMock,
            _tenantResolverMock);

        // Act
        Func<Task> act = async () => await authService.LoginAsync(request);

        // Assert
        await act.Should()
            .ThrowAsync<InvalidCredentialsException>()
            .WithMessage("E-mail ou senha inválidos.");

        await _usuarioRepositoryMock.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Login_WithInactiveUser_ShouldThrowInvalidCredentialsException()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "inativo@velyra.test",
            Senha = "senha"
        };

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Email = request.Email,
            SenhaHash = "hash-salvo",
            Ativo = false
        };

        _tenantResolverMock.ResolveTenantIdAsync().Returns(usuario.TenantId);

        _usuarioRepositoryMock
            .GetByEmailAsync(usuario.TenantId, request.Email)
            .Returns(usuario);

        var authService = new AuthService(
            _usuarioRepositoryMock,
            _passwordHasherMock,
            _tokenServiceMock,
            _tenantResolverMock);

        // Act
        Func<Task> act = async () => await authService.LoginAsync(request);

        // Assert
        await act.Should()
            .ThrowAsync<InvalidCredentialsException>()
            .WithMessage("E-mail ou senha inválidos.");

        _passwordHasherMock.DidNotReceiveWithAnyArgs()
            .Verify(default!, default!);

        await _usuarioRepositoryMock.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Login_WithNonExistentUser_ShouldThrowInvalidCredentialsException()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "inexistente@velyra.test",
            Senha = "qualquer-senha"
        };

        var tenantId = Guid.NewGuid();
        _tenantResolverMock.ResolveTenantIdAsync().Returns(tenantId);

        _usuarioRepositoryMock
            .GetByEmailAsync(tenantId, request.Email)
            .Returns((Usuario?)null);

        var authService = new AuthService(
            _usuarioRepositoryMock,
            _passwordHasherMock,
            _tokenServiceMock,
            _tenantResolverMock);

        // Act
        Func<Task> act = async () => await authService.LoginAsync(request);

        // Assert
        await act.Should()
            .ThrowAsync<InvalidCredentialsException>()
            .WithMessage("E-mail ou senha inválidos.");

        _passwordHasherMock.DidNotReceiveWithAnyArgs()
            .Verify(default!, default!);

        _tokenServiceMock.DidNotReceiveWithAnyArgs()
            .GenerateAccessToken(default!);

        await _usuarioRepositoryMock.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Login_WithoutResolvedTenant_ShouldRejectWithoutLookingUpUser()
    {
        var request = new LoginRequest { Email = "usuario@velyra.test", Senha = "senha" };
        _tenantResolverMock.ResolveTenantIdAsync().Returns((Guid?)null);

        var authService = new AuthService(
            _usuarioRepositoryMock,
            _passwordHasherMock,
            _tokenServiceMock,
            _tenantResolverMock);

        var act = async () => await authService.LoginAsync(request);

        await act.Should().ThrowAsync<InvalidCredentialsException>();
        await _usuarioRepositoryMock.DidNotReceiveWithAnyArgs()
            .GetByEmailAsync(default, default!);
        await _usuarioRepositoryMock.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Refresh_WithActiveToken_ShouldRotateTokenPair()
    {
        var tenantId = Guid.NewGuid();
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Ativo = true,
            RefreshTokens =
            [
                new RefreshToken
                {
                    TokenHash = "current-hash",
                    ExpiraEm = DateTime.UtcNow.AddDays(1)
                }
            ]
        };
        var currentToken = usuario.RefreshTokens.Single();
        var accessExpiresAt = DateTime.UtcNow.AddMinutes(15);
        var refreshExpiresAt = DateTime.UtcNow.AddDays(7);

        _tenantResolverMock.ResolveTenantIdAsync().Returns(tenantId);
        _tokenServiceMock.HashRefreshToken("current-token").Returns("current-hash");
        _usuarioRepositoryMock
            .GetByRefreshTokenHashAsync(tenantId, "current-hash")
            .Returns(usuario);
        _tokenServiceMock.GenerateAccessToken(usuario)
            .Returns(("new-access-token", accessExpiresAt));
        _tokenServiceMock.GenerateRefreshToken()
            .Returns(("new-refresh-token", refreshExpiresAt));
        _tokenServiceMock.HashRefreshToken("new-refresh-token").Returns("new-hash");

        var authService = new AuthService(
            _usuarioRepositoryMock,
            _passwordHasherMock,
            _tokenServiceMock,
            _tenantResolverMock);
        var before = DateTime.UtcNow;

        var result = await authService.RefreshAsync(
            new RefreshTokenRequest { RefreshToken = "current-token" });

        result.AccessToken.Should().Be("new-access-token");
        result.RefreshToken.Should().Be("new-refresh-token");
        result.ExpiresAt.Should().Be(accessExpiresAt);
        currentToken.RevogadoEm.Should().BeOnOrAfter(before);
        currentToken.SubstituidoPorTokenHash.Should().Be("new-hash");
        usuario.RefreshTokens.Should().HaveCount(2);
        usuario.RefreshTokens.Should().ContainSingle(r =>
            r.TokenHash == "new-hash" && r.ExpiraEm == refreshExpiresAt);
        await _usuarioRepositoryMock.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task Refresh_WithExpiredToken_ShouldRejectWithoutIssuingTokens()
    {
        var tenantId = Guid.NewGuid();
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Ativo = true,
            RefreshTokens =
            [
                new RefreshToken
                {
                    TokenHash = "expired-hash",
                    ExpiraEm = DateTime.UtcNow.AddMinutes(-1)
                }
            ]
        };

        _tenantResolverMock.ResolveTenantIdAsync().Returns(tenantId);
        _tokenServiceMock.HashRefreshToken("expired-token").Returns("expired-hash");
        _usuarioRepositoryMock
            .GetByRefreshTokenHashAsync(tenantId, "expired-hash")
            .Returns(usuario);

        var authService = new AuthService(
            _usuarioRepositoryMock,
            _passwordHasherMock,
            _tokenServiceMock,
            _tenantResolverMock);

        var act = () => authService.RefreshAsync(
            new RefreshTokenRequest { RefreshToken = "expired-token" });

        await act.Should().ThrowAsync<InvalidRefreshTokenException>();
        _tokenServiceMock.DidNotReceiveWithAnyArgs().GenerateAccessToken(default!);
        await _usuarioRepositoryMock.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Refresh_WithRevokedToken_ShouldRejectReuse()
    {
        var tenantId = Guid.NewGuid();
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Ativo = true,
            RefreshTokens =
            [
                new RefreshToken
                {
                    TokenHash = "revoked-hash",
                    ExpiraEm = DateTime.UtcNow.AddDays(1),
                    RevogadoEm = DateTime.UtcNow.AddMinutes(-1)
                }
            ]
        };

        _tenantResolverMock.ResolveTenantIdAsync().Returns(tenantId);
        _tokenServiceMock.HashRefreshToken("revoked-token").Returns("revoked-hash");
        _usuarioRepositoryMock
            .GetByRefreshTokenHashAsync(tenantId, "revoked-hash")
            .Returns(usuario);

        var authService = new AuthService(
            _usuarioRepositoryMock,
            _passwordHasherMock,
            _tokenServiceMock,
            _tenantResolverMock);

        var act = () => authService.RefreshAsync(
            new RefreshTokenRequest { RefreshToken = "revoked-token" });

        await act.Should().ThrowAsync<InvalidRefreshTokenException>();
        _tokenServiceMock.DidNotReceiveWithAnyArgs().GenerateAccessToken(default!);
        await _usuarioRepositoryMock.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Refresh_WithoutResolvedTenant_ShouldRejectWithoutLookingUpToken()
    {
        _tenantResolverMock.ResolveTenantIdAsync().Returns((Guid?)null);
        var authService = new AuthService(
            _usuarioRepositoryMock,
            _passwordHasherMock,
            _tokenServiceMock,
            _tenantResolverMock);

        var act = () => authService.RefreshAsync(
            new RefreshTokenRequest { RefreshToken = "refresh-token" });

        await act.Should().ThrowAsync<InvalidRefreshTokenException>();
        await _usuarioRepositoryMock.DidNotReceiveWithAnyArgs()
            .GetByRefreshTokenHashAsync(default, default!);
        await _usuarioRepositoryMock.DidNotReceive().SaveChangesAsync();
    }
}
