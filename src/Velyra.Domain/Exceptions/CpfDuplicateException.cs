using System;

namespace Velyra.Domain.Exceptions;

public class CpfDuplicateException : Exception
{
    public CpfDuplicateException(string message) : base(message)
    {
    }
}
