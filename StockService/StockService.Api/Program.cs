using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Serilog;
using StockService.Application.Services;
using StockService.Application.Interfaces;
using StockService.Application.Settings;
using StockService.Domain.Interfaces;
using StockService.Infrastructure.Data;
using StockService.Infrastructure.Repositories;
using StockService.Infrastructure.BackgroundServices;
using StockService.Api.Filters;

var builder = WebApplication.CreateBuilder(args);

// Configurar Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Ensure Kestrel reads configuration for endpoints/certificates from appsettings
builder.WebHost.ConfigureKestrel((context, options) =>
{
    options.Configure(context.Configuration.GetSection("Kestrel"));
});

// Carregar configurações JWT
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>();
if (jwtSettings == null)
    throw new InvalidOperationException("JwtSettings não configuradas em appsettings.json");

var services = builder.Services;

// EF Core
builder.Services.AddDbContext<StockDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT AUTHENTICATION
var key = Encoding.ASCII.GetBytes(jwtSettings.SecretKey);
builder.Services.AddAuthentication(x =>
{
    x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(x =>
{
    x.RequireHttpsMetadata = false;
    x.SaveToken = true;
    x.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtSettings.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

// DI
services.AddSingleton(jwtSettings);
services.AddScoped<IAuthService, AuthService>();
services.AddScoped<IProductRepository, ProductRepository>();
services.AddScoped<IUserRepository, UserRepository>();
services.AddScoped<ProductService>();
services.AddScoped<UserAuthService>();

// Background consumer - será iniciado mas com tratamento de erro se RabbitMQ não estiver disponível
try
{
    services.AddHostedService<OrderConfirmedConsumer>();
}
catch (Exception ex)
{
    Log.Warning($"Falha ao registrar OrderConfirmedConsumer: {ex.Message}");
}

// CONTROLLERS & SWAGGER & FILTERS
services.AddControllers(options =>
{
    // Registrar filtro global de exceções
    options.Filters.Add<GlobalExceptionFilter>();
});
services.AddEndpointsApiExplorer();
services.AddSwaggerGen();
services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Redirect HTTP to HTTPS when certificate is available
app.UseHttpsRedirection();

// Aplicar migrações automáticas (com tratamento de erro)
try
{
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<StockDbContext>();
        dbContext.Database.Migrate();
    }
}
catch (Exception ex)
{
    Log.Warning($"Erro ao aplicar migrações: {ex.Message}. Continuando...");
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
