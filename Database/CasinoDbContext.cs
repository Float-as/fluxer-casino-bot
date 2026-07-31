using CasinoBot.Models.Entities;
using CasinoBot.Models.Entities.Roulette;
using Microsoft.EntityFrameworkCore;

namespace CasinoBot.Database;

public class CasinoDbContext(DbContextOptions<CasinoDbContext> options) : DbContext(options)
{
    public DbSet<CasinoUser> Users => Set<CasinoUser>();
    public DbSet<RouletteGame> RouletteGames => Set<RouletteGame>();
    public DbSet<RouletteBet> RouletteBets => Set<RouletteBet>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CasinoUser>(entity =>
        {
            entity.HasIndex(e => e.UserId).IsUnique();
        });
        
        modelBuilder.Entity<RouletteGame>(entity =>
        {
            entity.HasIndex(e => e.Id).IsUnique();
        });
        
        modelBuilder.Entity<RouletteBet>(entity =>
        {
            entity.HasIndex(e => e.Id).IsUnique();
        });
    }
}