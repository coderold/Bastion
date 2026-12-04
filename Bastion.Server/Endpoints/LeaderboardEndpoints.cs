using System.Text.RegularExpressions;
using Bastion.Server.Data;
using Bastion.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace Bastion.Server.Endpoints;

public static partial class LeaderboardEndpoints
{
    [GeneratedRegex("^[a-zA-Z0-9_-]{1,64}$")]
    private static partial Regex BoardIdRegex();

    public static void MapLeaderboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/leaderboard").WithTags("Leaderboard").RequireAuthorization();

        group.MapPost("/{boardId}/submit", async (
            string boardId,
            SubmitScoreRequest request,
            HttpContext http,
            BastionDbContext db) =>
        {
            if (!BoardIdRegex().IsMatch(boardId))
                return Results.BadRequest(new { error = "boardId must be 1-64 chars of [a-zA-Z0-9_-]." });

            if (request.Score < 0)
                return Results.BadRequest(new { error = "Score must be non-negative." });

            var userId = http.User.GetBastionUserId();
            if (userId is null)
                return Results.Unauthorized();

            var entry = await db.LeaderboardEntries
                .FirstOrDefaultAsync(e => e.BoardId == boardId && e.UserId == userId);
            var improved = entry is null || request.Score > entry.Score;

            if (entry is null)
            {
                db.LeaderboardEntries.Add(new LeaderboardEntry
                {
                    UserId = userId.Value,
                    BoardId = boardId,
                    Score = request.Score,
                    SubmittedAt = DateTime.UtcNow
                });
            }
            else if (improved)
            {
                entry.Score = request.Score;
                entry.SubmittedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                improved,
                bestScore = improved ? request.Score : entry!.Score
            });
        });

        group.MapGet("/{boardId}/top", async (
            string boardId,
            int? count,
            BastionDbContext db) =>
        {
            if (!BoardIdRegex().IsMatch(boardId))
                return Results.BadRequest(new { error = "boardId must be 1-64 chars of [a-zA-Z0-9_-]." });

            var take = Math.Clamp(count ?? 10, 1, 100);

            var top = await db.LeaderboardEntries
                .Where(e => e.BoardId == boardId)
                .OrderByDescending(e => e.Score)
                .ThenBy(e => e.SubmittedAt)
                .Take(take)
                .Join(db.Users, e => e.UserId, u => u.Id,
                    (e, u) => new { u.DisplayName, e.Score })
                .ToListAsync();

            return Results.Ok(top);
        });

        group.MapGet("/{boardId}/rank", async (
            string boardId,
            HttpContext http,
            BastionDbContext db) =>
        {
            if (!BoardIdRegex().IsMatch(boardId))
                return Results.BadRequest(new { error = "boardId must be 1-64 chars of [a-zA-Z0-9_-]." });

            var userId = http.User.GetBastionUserId();
            if (userId is null)
                return Results.Unauthorized();

            var entry = await db.LeaderboardEntries
                .FirstOrDefaultAsync(e => e.BoardId == boardId && e.UserId == userId);
            if (entry is null)
                return Results.NotFound(new { error = "No score submitted for this board yet." });

            // Competition rank: 1 + number of strictly higher scores (ties share a rank).
            var higher = await db.LeaderboardEntries
                .CountAsync(e => e.BoardId == boardId && e.Score > entry.Score);

            return Results.Ok(new { rank = higher + 1, score = entry.Score });
        });
    }
}

public record SubmitScoreRequest(long Score);

public static class ClaimsPrincipalExtensions
{
    /// <summary>Reads the player id from the JWT "sub" claim.</summary>
    public static Guid? GetBastionUserId(this System.Security.Claims.ClaimsPrincipal user)
    {
        var sub = user.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}
