namespace SalesService.Domain.Exceptions;

/// <summary>
/// Exceção lançada quando dados de entrada falham em validação.
/// Retorna HTTP 400.
/// </summary>
public class ValidationException : ApplicationException
{
    /// <summary>
    /// Dicionário com campo e mensagem de erro para validações múltiplas.
    /// </summary>
    public Dictionary<string, string> Errors { get; set; } = new();

    public ValidationException(string message)
        : base(
            message: message,
            errorCode: "VALIDATION_ERROR",
            httpStatusCode: 400
        )
    {
    }

    public ValidationException(string fieldName, string message)
        : base(
            message: message,
            errorCode: "VALIDATION_ERROR",
            httpStatusCode: 400
        )
    {
        Errors[fieldName] = message;
    }

    public ValidationException(Dictionary<string, string> errors)
        : base(
            message: "Uma ou mais validações falharam.",
            errorCode: "VALIDATION_ERROR",
            httpStatusCode: 400
        )
    {
        Errors = errors;
    }
}
