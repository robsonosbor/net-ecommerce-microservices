namespace StockService.Domain.Exceptions;

/// <summary>
/// Exceção lançada quando um erro interno do servidor ocorre.
/// Retorna HTTP 500.
/// </summary>
public class InternalServerException : ApplicationException
{
    public InternalServerException(string message, Exception? innerException = null)
        : base(
            message: message,
            errorCode: "INTERNAL_SERVER_ERROR",
            httpStatusCode: 500,
            innerException: innerException
        )
    {
    }
}
