using CasinoBot.Database;
using CasinoBot.Models;
using CasinoBot.Models.Entities;
using CasinoBot.Models.Entities.Roulette;
using Fluxer.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CasinoBot.Services;

public interface ICasinoDatabaseService
{
    Task EnsureUsersCreated(List<GuildMember> guildMembers);
    Task DeleteOrphanedUsers(List<GuildMember> guildMembers);
    Task<ulong> IncrementWheelSpinsCountAsync(ulong userId);
    Task<ulong> IncrementBlackjackRoundCountAsync(ulong userId);
    Task<ulong> IncrementRouletteRoundCountAsync(ulong userId);
    Task<decimal> AddBalanceAsync(ulong userId, decimal amount);
    Task<decimal> GetBalanceAsync(ulong userId);
    Task<UpdateStatsResponse> UpdateStatsAsync(ulong userId, ulong spins, decimal blackjackWin, decimal rouletteWin);
    Task<CasinoUser?> GetProfile(ulong userId);
    Task<CasinoUser?> GetProfile(string username);
    Task<RouletteGame?> CreateRouletteGame(ulong messageId);
    Task<uint> GetRoulettePlayerCount(Guid gameId);
    Task<decimal> GetRouletteTotalBets(Guid gameId);
}

public class CasinoDatabaseService(
    IDbContextFactory<CasinoDbContext> contextFactory,
    ILogger<CasinoDatabaseService> logger)
    : ICasinoDatabaseService
{
    public async Task<ulong> IncrementWheelSpinsCountAsync(ulong userId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        
        var user = await context.Users.FindAsync(userId);
        if (user == null) throw new InvalidOperationException("User not found");

        ++user.WheelSpinsCount;
        await context.SaveChangesAsync();
        return user.WheelSpinsCount;
    }

    public async Task<ulong> IncrementBlackjackRoundCountAsync(ulong userId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        
        var user = await context.Users.FindAsync(userId);
        if (user == null) throw new InvalidOperationException("User not found");

        ++user.BlackjackRounds;
        await context.SaveChangesAsync();
        return user.BlackjackRounds;
    }

    public async Task<ulong> IncrementRouletteRoundCountAsync(ulong userId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        
        var user = await context.Users.FindAsync(userId);
        if (user == null) throw new InvalidOperationException("User not found");

        ++user.RouletteRounds;
        await context.SaveChangesAsync();
        return user.RouletteRounds;
    }

    public async Task<decimal> AddBalanceAsync(ulong userId, decimal amount)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        
        var user = await context.Users.FindAsync(userId);
        if (user == null) throw new InvalidOperationException("User not found");

        user.Balance += amount;
        await context.SaveChangesAsync();
        return user.Balance;
    }

    public async Task<decimal> GetBalanceAsync(ulong userId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        
        var user = await context.Users.FindAsync(userId);

        return user?.Balance ?? throw new InvalidOperationException("User not found");
    }

    public async Task<UpdateStatsResponse> UpdateStatsAsync(
        ulong userId, 
        ulong spins, 
        decimal blackjackWin,
        decimal rouletteWin)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        
        var user = await context.Users.FindAsync(userId);
        if (user == null) throw new InvalidOperationException("User not found");

        user.WheelSpinsCount += spins;
        user.BlackjackWinnings += blackjackWin;
        user.RouletteWinnings += rouletteWin;

        await context.SaveChangesAsync();

        return new UpdateStatsResponse
        {
            Spins = user.WheelSpinsCount,
            BlackjackWin = user.BlackjackWinnings,
            RouletteWin = user.RouletteWinnings,
            Balance = user.Balance
        };
    }

    public async Task<CasinoUser?> GetProfile(ulong userId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        
        return await context.Users.FirstOrDefaultAsync(x => x.UserId == userId);
    }
    
    public async Task<CasinoUser?> GetProfile(string username)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        
        return await context.Users.FirstOrDefaultAsync(x => x.UserName == username);
    }

    public async Task<RouletteGame?> CreateRouletteGame(ulong messageId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync();

        try
        {
            var date = DateTime.UtcNow;
            var id = Guid.NewGuid();

            await context.RouletteGames.AddAsync(new RouletteGame
            {
                Id = id,
                MessageId = messageId,
                StartedAt = date,
                EndsAt = date.AddSeconds(30),
                Status = RouletteGameStatus.Betting
            });

            await context.SaveChangesAsync();

            await transaction.CommitAsync();

            return await context.RouletteGames.FirstOrDefaultAsync(x => x.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create roulette game!");
            await transaction.RollbackAsync();
        }

        return null;
    }

    public async Task<uint> GetRoulettePlayerCount(Guid gameId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var count = await context.RouletteBets
            .Where(x => x.GameId == gameId)
            .Select(x => x.UserId)
            .Distinct()
            .CountAsync();

        return (uint)count;
    }

    public async Task<decimal> GetRouletteTotalBets(Guid gameId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();

        var betSum = await context.RouletteBets
            .Where(x => x.GameId == gameId)
            .Select(x => x.Amount)
            .SumAsync();

        return betSum;
    }

    public async Task EnsureUsersCreated(List<GuildMember> guildMembers)
    {
        if (!guildMembers.Any())
            return;
        
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync();
        
        try
        {
            var existingUsers = context.Users
                .Where(u => guildMembers.Select(d => d.UserId).Contains(u.UserId))
                .AsNoTracking();
            
            var userMap = new Dictionary<ulong, CasinoUser>();
            foreach (var existingUser in existingUsers)
            {
                userMap[existingUser.UserId] = existingUser;
            }

            List<CasinoUser> usersToAdd = new();
            foreach (var member in guildMembers)
            {
                if (!userMap.TryGetValue(member.UserId, out var existingUser))
                {
                    logger.LogInformation("{Username} will be added to the database", member.User.Username);
                    
                    usersToAdd.Add(new CasinoUser
                    {
                        UserId = member.UserId,
                        UserName = member.User.Username,
                        WheelSpinsCount = 0L,
                        BlackjackWinnings = 0m,
                        RouletteWinnings = 0m,
                        Balance = 100, // TODO: Add initial balance to configuration later
                        BlackjackRounds = 0L,
                        RouletteRounds = 0L,
                        CreationDate =  DateTime.UtcNow,
                        LastUpdate =  DateTime.UtcNow
                    });
                }
            }

            if (usersToAdd.Any())
            {
                logger.LogInformation("{Count} users were missing from the database. Creating...", usersToAdd.Count);
                context.Users.AddRange(usersToAdd);
                await context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            else
            {
                logger.LogInformation("No users were missing in the database. Procedure finished successfully.");
            }
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            logger.LogError(ex, "Failed to ensure users created for guild: {GuildId}", 
                guildMembers.First().GuildId);
            throw;
        }
    }
    
    public async Task DeleteOrphanedUsers(List<GuildMember> guildMembers)
    {
        if (!guildMembers.Any())
            return;
        
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync();

        try
        {
            var orphanedUsers = context.Users
                .Where(u => !guildMembers.Select(d => d.UserId).Contains(u.UserId))
                .AsNoTracking();

            if (orphanedUsers.Any())
            {
                logger.LogInformation("{Count} orphaned users found. Removing...", orphanedUsers.Count());
                context.Users.RemoveRange(orphanedUsers);
            
                await context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            else
            {
                logger.LogInformation("No orphaned users were found. Procedure finished successfully.");
            }
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            logger.LogError(ex, "Failed to delete orphaned users: {GuildId}", 
                guildMembers.First().GuildId);
            throw;
        }
    }
}
