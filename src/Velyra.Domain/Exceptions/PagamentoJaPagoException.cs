namespace Velyra.Domain.Exceptions;

public class PagamentoJaPagoException : Exception
{
    public PagamentoJaPagoException()
        : base("O pagamento informado já foi baixado.")
    {
    }
}