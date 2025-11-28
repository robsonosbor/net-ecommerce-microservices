namespace SalesService.Domain.Exceptions;

/// <summary>
/// Exceção lançada quando há um conflito com a operação (ex: duplicata).
/// Retorna HTTP 409.
/// </summary>
public class ConflictException : ApplicationException
{
    public ConflictException(string message)
        : base(
            message: message,
            errorCode: "CONFLICT",
            httpStatusCode: 409
        )
    {
    }

    public ConflictException(string resourceName, string fieldName, string value)
        : base(
            message: $"{resourceName} com {fieldName} '{value}' já existe.",
            errorCode: "CONFLICT",
            httpStatusCode: 409
        )
    {
    }
}
