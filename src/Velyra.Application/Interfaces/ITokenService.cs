using Velyra.Domain.Entities;

namespace Velyra.Application.Interfaces;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(Usuario usuario);
    (string Token, DateTime ExpiresAt) GenerateRefreshToken();
    string HashRefreshToken(string refreshToken);
}