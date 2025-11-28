using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Ensure Kestrel reads configuration for endpoints/certificates from appsettings
builder.WebHost.ConfigureKestrel((context, options) =>
{
    options.Configure(context.Configuration.GetSection("Kestrel"));
});
// Load JWT settings from appsettings
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");
var issuer = jwtSettings["Issuer"] ?? throw new InvalidOperationException("JWT Issuer not configured");
var audience = jwtSettings["Audience"] ?? throw new InvalidOperationException("JWT Audience not configured");

// Add YARP Reverse Proxy
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// Add JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsJsonAsync(new { error = "Unauthorized: Invalid or missing token" });
            },
            OnAuthenticationFailed = context =>
            {
                context.NoResult();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsJsonAsync(new { error = $"Authentication failed: {context.Exception.Message}" });
            }
        };
    });

// Add Authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("JwtPolicy", policy =>
    {
        policy.AuthenticationSchemes.Add(JwtBearerDefaults.AuthenticationScheme);
        policy.RequireAuthenticatedUser();
    });
});

// Add CORS for local development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

// Add HTTP client factory for health checks
builder.Services.AddHttpClient();

// Add health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure HTTP pipeline
// Redirect HTTP to HTTPS when possible
app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("AllowAll");

// Health check endpoints (public)
app.MapHealthChecks("/health").AllowAnonymous();

// Authentication and Authorization middleware
app.UseAuthentication();
app.UseAuthorization();

// Gateway status endpoint (public)
app.MapGet("/gateway/status", async (IHttpClientFactory httpFactory) =>
{
    var salesClient = httpFactory.CreateClient();
    var stockClient = httpFactory.CreateClient();
    
    try
    {
        var salesHealth = await salesClient.GetAsync("http://localhost:5263/health").ConfigureAwait(false);
        var stockHealth = await stockClient.GetAsync("http://localhost:5057/health").ConfigureAwait(false);
        
        return Results.Ok(new
        {
            gateway = "OK",
            salesService = salesHealth.IsSuccessStatusCode ? "UP" : "DOWN",
            stockService = stockHealth.IsSuccessStatusCode ? "UP" : "DOWN",
            timestamp = DateTime.UtcNow
        });
    }
    catch (Exception)
    {
        return Results.StatusCode(503);
    }
}).AllowAnonymous();

// YARP Reverse Proxy
app.MapReverseProxy();

app.Run();

