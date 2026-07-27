using CasinoBot.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CasinoBot.Database;

public class CasinoDbContext(DbContextOptions<CasinoDbContext> options) : DbContext(options)
{
    public DbSet<CasinoUser> Users => Set<CasinoUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CasinoUser>(entity =>
        {
            entity.HasIndex(e => e.UserId).IsUnique();
        });
    }
}