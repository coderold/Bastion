using Bastion.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace Bastion.Server.Data;

public class BastionDbContext(DbContextOptions<BastionDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            // Unique where present: guests have no email, registered users have no device id.
            entity.HasIndex(u => u.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            entity.HasIndex(u => u.DeviceId).IsUnique().HasFilter("[DeviceId] IS NOT NULL");
        });
    }
}
