using Microsoft.AspNetCore.Mvc;
using SalesService.Application.DTOs;
using SalesService.Application.Services;
using SalesService.Domain.Exceptions;
using DomainAppEx = SalesService.Domain.Exceptions.ApplicationException;

namespace SalesService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(UserAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto request)
    {
        try
        {
            _logger.LogInformation("Tentativa de registro com email {Email}", request?.Email);

            if (!ModelState.IsValid)
                throw new ValidationException(
                    new Dictionary<string, string> { { "request", "Dados de entrada inválidos" } }
                );

            if (request == null)
                throw new ValidationException("request", "Dados do usuário não podem ser nulos");

            if (string.IsNullOrWhiteSpace(request.Email))
                throw new ValidationException("Email", "Email não pode ser vazio");

            if (string.IsNullOrWhiteSpace(request.FullName))
                throw new ValidationException("FullName", "Nome completo não pode ser vazio");

            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
                throw new ValidationException("Password", "Senha deve ter no mínimo 6 caracteres");

            var result = await _authService.RegisterAsync(request);
            if (result == null)
            {
                _logger.LogWarning("Tentativa de registro com email já existente: {Email}", request.Email);
                throw new ConflictException("Usuário", "Email", request.Email);
            }

            _logger.LogInformation("Usuário registrado com sucesso: {Email}", request.Email);
            return Ok(result);
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao registrar usuário");
            throw new InternalServerException("Registrar usuário", ex);
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto request)
    {
        try
        {
            _logger.LogInformation("Tentativa de login com email {Email}", request?.Email);

            if (!ModelState.IsValid)
                throw new ValidationException(
                    new Dictionary<string, string> { { "request", "Dados de entrada inválidos" } }
                );

            if (request == null)
                throw new ValidationException("request", "Dados de login não podem ser nulos");

            if (string.IsNullOrWhiteSpace(request.Email))
                throw new ValidationException("Email", "Email não pode ser vazio");

            if (string.IsNullOrWhiteSpace(request.Password))
                throw new ValidationException("Password", "Senha não pode ser vazia");

            var result = await _authService.LoginAsync(request);
            if (result == null)
            {
                _logger.LogWarning("Login falhou para email {Email}: credenciais inválidas", request.Email);
                throw new UnauthorizedException("Email ou senha incorretos.");
            }

            _logger.LogInformation("Login bem-sucedido para email {Email}", request.Email);
            return Ok(result);
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao fazer login");
            throw new InternalServerException("Fazer login", ex);
        }
    }
}
