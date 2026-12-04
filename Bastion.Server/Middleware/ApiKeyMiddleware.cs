using System.Text.Json;

namespace Bastion.Server.Middleware;

/// <summary>
/// Rejects any request that does not carry a valid X-Api-Key header.
/// /health is exempt so deployment platforms and the Unity setup wizard can probe the server.
/// Runs before authentication and authorization so nothing player-specific
/// can be reached with a missing or wrong app key.
/// </summary>
public class ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private const string HeaderName = "X-Api-Key";

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }

        var expected = configuration["ApiKey"];
        var provided = context.Request.Headers[HeaderName].FirstOrDefault();

        if (string.IsNullOrEmpty(expected)
            || string.IsNullOrEmpty(provided)
            || !string.Equals(expected, provided, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(
                """{"error":"Missing or invalid API key."}""");
            return;
        }

        await next(context);
    }
}
