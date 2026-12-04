using System.ComponentModel.DataAnnotations;
using Bastion.Server.Data;
using Bastion.Server.Models;
using Bastion.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace Bastion.Server.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", async (
            RegisterRequest request,
            BastionDbContext db,
            ITokenService tokens) =>
        {
            if (!new EmailAddressAttribute().IsValid(request.Email))
                return Results.BadRequest(new { error = "Invalid email address." });

            if (request.Password is not { Length: >= 8 })
                return Results.BadRequest(new { error = "Password must be at least 8 characters." });

            var email = request.Email.Trim().ToLowerInvariant();
            var exists = await db.Users.AnyAsync(u => u.Email == email);
            if (exists)
                return Results.Conflict(new { error = "An account with that email already exists." });

            var user = new AppUser
            {
                Id = Guid.NewGuid(),
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                DisplayName = string.IsNullOrWhiteSpace(request.DisplayName)
                    ? email.Split('@')[0]
                    : request.DisplayName.Trim(),
                IsGuest = false,
                CreatedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return Results.Ok(new AuthResponse(tokens.IssueToken(user.Id), user.Id));
        });

        group.MapPost("/login", async (
            LoginRequest request,
            BastionDbContext db,
            ITokenService tokens) =>
        {
            var email = request.Email?.Trim().ToLowerInvariant();
            if (email is null || request.Password is null)
                return Results.BadRequest(new { error = "Email and password are required." });

            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user is null || user.PasswordHash is null
                || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return Results.Unauthorized();

            return Results.Ok(new AuthResponse(tokens.IssueToken(user.Id), user.Id));
        });

        group.MapPost("/guest", async (
            GuestRequest request,
            BastionDbContext db,
            ITokenService tokens) =>
        {
            if (string.IsNullOrWhiteSpace(request.DeviceId))
                return Results.BadRequest(new { error = "DeviceId is required." });

            var deviceId = request.DeviceId.Trim();
            var user = await db.Users.FirstOrDefaultAsync(u => u.DeviceId == deviceId);
            if (user is null)
            {
                user = new AppUser
                {
                    Id = Guid.NewGuid(),
                    DeviceId = deviceId,
                    DisplayName = $"Guest-{Random.Shared.Next(1000, 9999)}",
                    IsGuest = true,
                    CreatedAt = DateTime.UtcNow
                };
                db.Users.Add(user);
                await db.SaveChangesAsync();
            }

            return Results.Ok(new AuthResponse(tokens.IssueToken(user.Id), user.Id));
        });
    }
}

public record RegisterRequest(string Email, string Password, string? DisplayName);
public record LoginRequest(string Email, string Password);
public record GuestRequest(string DeviceId);
public record AuthResponse(string Token, Guid UserId);
