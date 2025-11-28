namespace SalesService.Domain.Exceptions;

/// <summary>
/// Exceção base para exceções de aplicação customizadas.
/// Todas as exceções de negócio devem herdar dessa classe.
/// </summary>
public abstract class ApplicationException : Exception
{
    /// <summary>
    /// Código único para identificar o tipo de erro.
    /// </summary>
    public string ErrorCode { get; set; }

    /// <summary>
    /// HTTP Status Code apropriado para essa exceção.
    /// </summary>
    public int HttpStatusCode { get; set; }

    protected ApplicationException(string message, string errorCode, int httpStatusCode, Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        HttpStatusCode = httpStatusCode;
    }
}
