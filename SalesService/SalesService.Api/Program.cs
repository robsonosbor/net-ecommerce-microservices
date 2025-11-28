using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Serilog;
using SalesService.Infrastructure.Context;
using SalesService.Infrastructure.Repositories;
using SalesService.Domain.Interfaces;
using SalesService.Application.Services;
using SalesService.Infrastructure.Services;
using SalesService.Application.Services.Events;
using SalesService.Application.Settings;
using SalesService.Api.Filters;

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

// --------------------------------------
// DATABASE (EF Core)
// --------------------------------------
builder.Services.AddDbContext<SalesDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SalesDb")));

// --------------------------------------
// JWT AUTHENTICATION
// --------------------------------------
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

// --------------------------------------
// DEPENDENCY INJECTION
// --------------------------------------
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<UserAuthService>();
// RabbitMQ publisher
builder.Services.AddSingleton<IMessagePublisher, RabbitMQPublisher>();
// HttpClient para validar estoque no StockService (config: StockService:BaseUrl ou env STOCKSERVICE_BASEURL)
builder.Services.AddHttpClient("stock", client =>
{
    var baseUrl = builder.Configuration.GetValue<string>("StockService:BaseUrl") ?? Environment.GetEnvironmentVariable("STOCKSERVICE_BASEURL") ?? "http://localhost:6001";
    client.BaseAddress = new Uri(baseUrl);
});

// --------------------------------------
// CONTROLLERS & SWAGGER & FILTERS
// --------------------------------------
builder.Services.AddControllers(options =>
{
    // Registrar filtro global de exceções
    options.Filters.Add<GlobalExceptionFilter>();
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Optional: CORS (ideal em microsserviços)
builder.Services.AddCors(options =>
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
        var dbContext = scope.ServiceProvider.GetRequiredService<SalesDbContext>();
        dbContext.Database.Migrate();
    }
}
catch (Exception ex)
{
    Log.Warning($"Erro ao aplicar migrações: {ex.Message}. Continuando...");
}

// --------------------------------------
// MIDDLEWARE PIPELINE
// --------------------------------------
app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

