namespace Velyra.Domain.Exceptions;

public class InvalidRefreshTokenException : Exception
{
    public InvalidRefreshTokenException()
        : base("Token de atualização inválido.")
    {
    }
}
