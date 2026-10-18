
using FluentAssertions;
using Velyra.Infrastructure.Security;

namespace Velyra.UnitTests;

public class PasswordHasherTests
{
    private readonly PasswordHasher _passwordHasher = new();

    [Fact]
    public void Hash_ShouldNotReturnPlainTextPassword()
    {
        const string password = "Senha@123";

        var hash = _passwordHasher.Hash(password);

        hash.Should().NotBeNullOrWhiteSpace();
        hash.Should().NotBe(password);
    }

    [Fact]
    public void Verify_WithCorrectPassword_ShouldReturnTrue()
    {
        const string password = "Senha@123";
        var hash = _passwordHasher.Hash(password);

        var result = _passwordHasher.Verify(password, hash);

        result.Should().BeTrue();
    }

    [Fact]
    public void Verify_WithIncorrectPassword_ShouldReturnFalse()
    {
        const string password = "Senha@123";
        var hash = _passwordHasher.Hash(password);

        var result = _passwordHasher.Verify("SenhaErrada@123", hash);

        result.Should().BeFalse();
    }

    [Fact]
    public void Hash_WithSamePassword_ShouldGenerateDifferentHashes()
    {
        const string password = "Senha@123";

        var firstHash = _passwordHasher.Hash(password);
        var secondHash = _passwordHasher.Hash(password);

        firstHash.Should().NotBe(secondHash);
    }
}
