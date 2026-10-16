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
}
