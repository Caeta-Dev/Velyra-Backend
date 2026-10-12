using Velyra.Application.DTOs.Auth;
using Velyra.Application.Interfaces;
using Velyra.Domain.Entities;
using Velyra.Domain.Exceptions;
using Velyra.Domain.Repositories;

namespace Velyra.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly ILoginTenantResolver _tenantResolver;

    public AuthService(
        IUsuarioRepository usuarioRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        ILoginTenantResolver tenantResolver)
    {
        _usuarioRepository = usuarioRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _tenantResolver = tenantResolver;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var tenantId = await _tenantResolver.ResolveTenantIdAsync();
        if (tenantId is null)
            throw new InvalidCredentialsException();

        var usuario = await _usuarioRepository.GetByEmailAsync(tenantId.Value, request.Email);

        if (usuario is null || !usuario.Ativo)
            throw new InvalidCredentialsException();

        if (!_passwordHasher.Verify(request.Senha, usuario.SenhaHash))
            throw new InvalidCredentialsException();

        var (accessToken, expiresAt) =
            _tokenService.GenerateAccessToken(usuario);

        var (refreshToken, refreshTokenExpiresAt) =
            _tokenService.GenerateRefreshToken();

        var refreshTokenHash =
            _tokenService.HashRefreshToken(refreshToken);

        usuario.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuario.Id,
            TokenHash = refreshTokenHash,
            ExpiraEm = refreshTokenExpiresAt
        });

        await _usuarioRepository.SaveChangesAsync();

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt
        };
    }
}
