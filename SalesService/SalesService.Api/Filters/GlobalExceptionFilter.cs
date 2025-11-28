using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SalesService.Domain.Exceptions;
using DomainAppException = SalesService.Domain.Exceptions.ApplicationException;
using DomainValidationException = SalesService.Domain.Exceptions.ValidationException;

namespace SalesService.Api.Filters;

/// <summary>
/// Filtro global que intercepta e trata exceções não capturadas.
/// Converte exceções de domínio em respostas HTTP padronizadas.
/// </summary>
public class GlobalExceptionFilter : IAsyncExceptionFilter
{
    private readonly ILogger<GlobalExceptionFilter> _logger;

    public GlobalExceptionFilter(ILogger<GlobalExceptionFilter> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task OnExceptionAsync(ExceptionContext context)
    {
        var exception = context.Exception;

        _logger.LogError(exception, "Exceção não tratada capturada pelo filtro global");

        var problemDetails = new ProblemDetails();

        if (exception is DomainAppException appException)
        {
            problemDetails.Title = "Erro de Aplicação";
            problemDetails.Detail = appException.Message;
            problemDetails.Status = appException.HttpStatusCode;
            context.HttpContext.Response.StatusCode = appException.HttpStatusCode;

            // Adicionar informações extras para ValidationException
            if (appException is DomainValidationException validationException && validationException.Errors.Any())
            {
                var extensions = new Dictionary<string, object?>
                {
                    { "errorCode", appException.ErrorCode },
                    { "errors", validationException.Errors }
                };
                problemDetails.Extensions = extensions;
            }
            else
            {
                var extensions = new Dictionary<string, object?>
                {
                    { "errorCode", appException.ErrorCode }
                };
                problemDetails.Extensions = extensions;
            }
        }
        else if (exception is ArgumentNullException argNullException)
        {
            problemDetails.Title = "Argumento Nulo";
            problemDetails.Detail = argNullException.Message;
            problemDetails.Status = StatusCodes.Status400BadRequest;
            context.HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            var extensions = new Dictionary<string, object?>
            {
                { "errorCode", "INVALID_ARGUMENT" }
            };
            problemDetails.Extensions = extensions;
        }
        else if (exception is InvalidOperationException invalidOpException)
        {
            problemDetails.Title = "Operação Inválida";
            problemDetails.Detail = invalidOpException.Message;
            problemDetails.Status = StatusCodes.Status400BadRequest;
            context.HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            var extensions = new Dictionary<string, object?>
            {
                { "errorCode", "INVALID_OPERATION" }
            };
            problemDetails.Extensions = extensions;
        }
        else
        {
            // Erro genérico não esperado
            problemDetails.Title = "Erro Interno do Servidor";
            problemDetails.Detail = "Ocorreu um erro inesperado. Por favor, tente novamente mais tarde.";
            problemDetails.Status = StatusCodes.Status500InternalServerError;
            context.HttpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            var extensions = new Dictionary<string, object?>
            {
                { "errorCode", "INTERNAL_SERVER_ERROR" }
            };
            problemDetails.Extensions = extensions;

            // Em produção, não expor detalhes do erro real
            if (!context.HttpContext.RequestServices
                    .GetRequiredService<IWebHostEnvironment>()
                    .IsProduction())
            {
                problemDetails.Extensions["detail"] = exception.Message;
            }
        }

        // Garantir que Type e Instance estejam preenchidos
        problemDetails.Type = problemDetails.Type ?? "https://api.example.com/errors/problem";
        problemDetails.Instance = context.HttpContext.Request.Path;

        context.Result = new ObjectResult(problemDetails);
        context.ExceptionHandled = true;

        return Task.CompletedTask;
    }
}
