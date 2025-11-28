namespace StockService.Domain.Exceptions;

/// <summary>
/// Exceção lançada quando um recurso não é encontrado.
/// Retorna HTTP 404.
/// </summary>
public class NotFoundException : ApplicationException
{
    public NotFoundException(string resourceName, Guid id)
        : base(
            message: $"{resourceName} com ID '{id}' não encontrado.",
            errorCode: "NOT_FOUND",
            httpStatusCode: 404
        )
    {
    }

    public NotFoundException(string message)
        : base(
            message: message,
            errorCode: "NOT_FOUND",
            httpStatusCode: 404
        )
    {
    }
}
