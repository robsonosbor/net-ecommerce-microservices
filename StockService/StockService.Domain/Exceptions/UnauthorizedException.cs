namespace StockService.Domain.Exceptions;

/// <summary>
/// Exceção lançada quando o usuário não tem permissão para executar a ação.
/// Retorna HTTP 401.
/// </summary>
public class UnauthorizedException : ApplicationException
{
    public UnauthorizedException(string message = "Credenciais inválidas ou usuário não autenticado.")
        : base(
            message: message,
            errorCode: "UNAUTHORIZED",
            httpStatusCode: 401
        )
    {
    }
}
