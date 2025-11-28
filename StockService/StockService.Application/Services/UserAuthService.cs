using StockService.Application.DTOs;
using StockService.Application.Settings;
using StockService.Domain.Entities;
using StockService.Domain.Interfaces;

namespace StockService.Application.Services;

public class UserAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IAuthService _authService;
    private readonly JwtSettings _jwtSettings;

    public UserAuthService(IUserRepository userRepository, IAuthService authService, JwtSettings jwtSettings)
    {
        _userRepository = userRepository;
        _authService = authService;
        _jwtSettings = jwtSettings;
    }

    public async Task<AuthResponseDto?> RegisterAsync(RegisterDto request)
    {
        // Verificar se o usuário já existe
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser != null)
            return null; // Usuário já existe

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            FullName = request.FullName,
            PasswordHash = _authService.HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        var token = await _authService.GenerateTokenAsync(user);
        return new AuthResponseDto
        {
            Token = token,
            Email = user.Email,
            FullName = user.FullName,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes)
        };
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginDto request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user == null || !user.IsActive)
            return null; // Usuário não encontrado ou inativo

        if (!_authService.VerifyPassword(request.Password, user.PasswordHash))
            return null; // Senha incorreta

        var token = await _authService.GenerateTokenAsync(user);
        return new AuthResponseDto
        {
            Token = token,
            Email = user.Email,
            FullName = user.FullName,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes)
        };
    }
}
