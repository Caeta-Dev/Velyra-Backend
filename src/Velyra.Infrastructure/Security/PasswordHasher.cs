using Microsoft.AspNetCore.Identity;
using Velyra.Application.Interfaces;
using Velyra.Domain.Entities;

namespace Velyra.Infrastructure.Security;

public class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<Usuario> _hasher = new();

    public string Hash(string password)
    {
        var usuario = new Usuario();

        return _hasher.HashPassword(usuario, password);
    }

    public bool Verify(string password, string passwordHash)
    {
        var usuario = new Usuario();

        var result = _hasher.VerifyHashedPassword(
            usuario,
            passwordHash,
            password);

        return result is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
    }
}