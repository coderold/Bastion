using System.Text.Json;
using Bastion.Server.Data;
using Bastion.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace Bastion.Server.Endpoints;

public static class SaveEndpoints
{
    private const int MaxSaveBytes = 1_048_576; // 1 MB

    public static void MapSaveEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/save").WithTags("Cloud Save").RequireAuthorization();

        group.MapPut("/", async (HttpContext http, BastionDbContext db) =>
        {
            var userId = http.User.GetBastionUserId();
            if (userId is null)
                return Results.Unauthorized();

            using var reader = new StreamReader(http.Request.Body);
            var json = await reader.ReadToEndAsync();

            if (string.IsNullOrWhiteSpace(json) || json.Length > MaxSaveBytes)
                return Results.Json(
                    new { error = "Save data must be a non-empty JSON object of at most 1 MB." },
                    statusCode: StatusCodes.Status413RequestEntityTooLarge);

            try
            {
                using var _ = JsonDocument.Parse(json); // reject malformed JSON
            }
            catch (JsonException)
            {
                return Results.BadRequest(new { error = "Body is not valid JSON." });
            }

            // Upsert the player's single slot (last write wins — documented v1 limitation).
            var slot = await db.SaveSlots.FirstOrDefaultAsync(s => s.UserId == userId);
            if (slot is null)
            {
                db.SaveSlots.Add(new SaveSlot { UserId = userId.Value, DataJson = json, UpdatedAt = DateTime.UtcNow });
            }
            else
            {
                slot.DataJson = json;
                slot.UpdatedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();
            return Results.Ok(new { saved = true });
        });

        group.MapGet("/", async (HttpContext http, BastionDbContext db) =>
        {
            var userId = http.User.GetBastionUserId();
            if (userId is null)
                return Results.Unauthorized();

            var slot = await db.SaveSlots.FirstOrDefaultAsync(s => s.UserId == userId);
            if (slot is null)
                return Results.NotFound(new { error = "No save data stored for this player." });

            return Results.Text(slot.DataJson, contentType: "application/json");
        });
    }
}
