using System;
using Bastion.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace Bastion.Server.Data;

public class BastionDbContext(DbContextOptions<BastionDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
}
