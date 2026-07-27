using CasinoBot.Database;
using CasinoBot.Models;
using CasinoBot.Models.Entities;
using Fluxer.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CasinoBot.Services;

public interface ICasinoDatabaseService
{
    Task EnsureUsersCreated(List<GuildMember> guildMembers);
    Task<ulong> IncrementWheelSpinsCountAsync(ulong userId);
    Task<ulong> IncrementBlackjackRoundCountAsync(ulong userId);
    Task<ulong> IncrementRouletteRoundCountAsync(ulong userId);
    Task<decimal> AddBalanceAsync(ulong userId, decimal amount);
    Task<decimal> GetBalanceAsync(ulong userId);
    Task<UpdateStatsResponse> UpdateStatsAsync(ulong userId, ulong spins, decimal blackjackWin, decimal rouletteWin);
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

    public async Task EnsureUsersCreated(List<GuildMember> guildMembers)
    {
        if (!guildMembers.Any())
            return;

        await using var context = await contextFactory.CreateDbContextAsync();
        
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var existingUsers = await context.Users
                .Where(u => guildMembers.Select(d => d.UserId).Contains(u.UserId))
                .AsNoTracking()
                .ToListAsync();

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
            }
            else
            {
                logger.LogInformation("No users were missing in the database");
            }

            await transaction.CommitAsync();
            logger.LogInformation("Procedure finished successfully.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            logger.LogError(ex, "Failed to ensure users created for guild: {GuildId}", 
                guildMembers.First().GuildId);
            throw;
        }
    }
}
