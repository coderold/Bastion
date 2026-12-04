using System.Text;
using Bastion.Server.Data;
using Bastion.Server.Endpoints;
using Bastion.Server.Middleware;
using Bastion.Server.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Fail fast if the operator has not replaced the placeholder secrets.
// A deployed instance must never run with the shipped demo values.
const string placeholderSecret = "replace-this-with-a-real-32-char-secret";
const string placeholderApiKey = "replace-this-with-a-generated-key";
if (builder.Configuration["Jwt:Secret"] is { } jwtSecret
    && (jwtSecret == placeholderSecret || jwtSecret.Length < 32))
{
    throw new InvalidOperationException(
        "Jwt:Secret must be a randomly generated value of at least 32 characters. " +
        "Set it via configuration or the JWT__SECRET environment variable.");
}
if (builder.Configuration["ApiKey"] is { } apiKey && apiKey == placeholderApiKey)
{
    throw new InvalidOperationException(
        "ApiKey must be a randomly generated value. " +
        "Set it via configuration or the APIKEY environment variable.");
}

builder.Services.AddDbContext<BastionDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton<ITokenService, TokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(option =>
    {
        option.MapInboundClaims = false; // keep "sub" as-is so endpoints can read it directly
        option.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!)),
            ValidateIssuer = false,
            ValidateAudience = false
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "Bastion API",
        Version = "v1",
        Description = "Self-hostable auth, leaderboard and cloud-save backend for Unity games."
    });

    // Document the app-level API key so it shows up in the Swagger UI.
    options.AddSecurityDefinition("ApiKey", new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.SecuritySchemeType.ApiKey,
        In = Microsoft.OpenApi.ParameterLocation.Header,
        Name = "X-Api-Key",
        Description = "App-level API key. Required on every endpoint except /health."
    });
    options.OperationFilter<ApiKeyOperationFilter>();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseMiddleware<ApiKeyMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

// Apply pending migrations on boot (dev + single-instance deploys).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BastionDbContext>();
    await db.Database.MigrateAsync();
}

app.MapAuthEndpoints();
app.MapLeaderboardEndpoints();
app.MapSaveEndpoints();

// Health: used by deployment platforms and the Unity setup wizard.
// No API key required, verifies the database connection too.
app.MapGet("/health", async (BastionDbContext db) =>
{
    var databaseUp = await db.Database.CanConnectAsync();
    return databaseUp
        ? Results.Ok(new { status = "healthy" })
        : Results.Json(new { status = "degraded", database = "unreachable" }, statusCode: 503);
});

app.Run();

public partial class Program { }

/// <summary>Adds the X-Api-Key header to every documented endpoint except /health.</summary>
public class ApiKeyOperationFilter : Swashbuckle.AspNetCore.SwaggerGen.IOperationFilter
{
    public void Apply(Microsoft.OpenApi.OpenApiOperation operation,
        Swashbuckle.AspNetCore.SwaggerGen.OperationFilterContext context)
    {
        if (context.ApiDescription.RelativePath?.StartsWith("health") == true)
            return;

        operation.Security ??= [];
        operation.Security.Add(new Microsoft.OpenApi.OpenApiSecurityRequirement
        {
            [new Microsoft.OpenApi.OpenApiSecuritySchemeReference("ApiKey")] = []
        });
    }
}
