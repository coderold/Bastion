using Bastion.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace Bastion.Server.Data;

public class BastionDbContext(DbContextOptions<BastionDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<LeaderboardEntry> LeaderboardEntries => Set<LeaderboardEntry>();
    public DbSet<SaveSlot> SaveSlots => Set<SaveSlot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            // Unique where present: guests have no email, registered users have no device id.
            entity.HasIndex(u => u.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            entity.HasIndex(u => u.DeviceId).IsUnique().HasFilter("[DeviceId] IS NOT NULL");
        });

        modelBuilder.Entity<LeaderboardEntry>(entity =>
        {
            // Composite index for top-N queries: BoardId ascending, Score descending.
            entity.HasIndex(e => new { e.BoardId, e.Score }).IsDescending(false, true);
            // One entry per player per board: submit is an upsert.
            entity.HasIndex(e => new { e.UserId, e.BoardId }).IsUnique();
        });

        modelBuilder.Entity<SaveSlot>(entity =>
        {
            // One save slot per player.
            entity.HasIndex(s => s.UserId).IsUnique();
        });
    }
}
