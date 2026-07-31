using System.Net;
using System.Text.Json;
using CasinoBot.Services;
using Fluxer.Net;
using Fluxer.Net.Commands;
using Microsoft.Extensions.Logging;

namespace CasinoBot.Commands;

[Group("casino")]
public class InfoCommands(
    ILogger<InfoCommands> logger,
    ICasinoDatabaseService casinoDatabaseService) : ModuleBase
{

    [Command("info")]
    public async Task Group()
    {
        var embed = new EmbedBuilder()
            .WithColor(0x5865F2)
            .WithTitle("Casino Commands")
            .WithDescription("Available casino commands:")
            .AddField(
                "💰 Economy",
                """
                `!casino balance`
                Check your current casino balance.
                
                `!casino wheel`
                Spin daily reward wheel.
                """)
            .AddField(
                "🎲 Games",
                """
                `!casino blackjack`
                Play blackjack against the dealer.

                `!casino roulette`
                Roll the dice and try your luck.
                """)
            .AddField(
                "📊 Account",
                """
                `!casino profile`
                View your casino profile.

                `!casino richest`
                View the richest players.
                
                `!casino leaderboard`
                View the best players.
                """)
            .WithFooter("Use !casino <command> to get started")
            .WithCurrentTimestamp()
            .Build();

        await ReplyAsync(embeds:
        [
            embed
        ]);
    }
    
    [Command("balance")]
    [Summary("Check user casino balance")]
    public async Task BalanceCommand()
    {
        var user = Context.User;

        var balance = await casinoDatabaseService.GetBalanceAsync(user.Id);
        
        logger.LogInformation("Avatar url: {url}", Context.User.GetAvatarUrl());

        var embed = new EmbedBuilder()
            .WithColor(0x2ECC71)
            .WithTitle("💰 Casino Balance")
            .WithAuthor(
                Context.User.DisplayName,
                Context.User.GetAvatarUrl())
            .WithDescription("Your current casino wallet")
            .AddField("Balance", $"**${balance:N2}**", true)
            .AddField("Player Name", $"`{user.DisplayName} ({user.Username})`", true)
            .WithFooter("Mancave Casino")
            .WithCurrentTimestamp()
            .Build();

        await ReplyAsync(embeds:
        [
            embed
        ]);
    }
    
    [Command("profile")]
    [Summary("Check user casino profile")]
    public async Task ProfileCommand([Remainder] string userName = "")
    {
        SocketUser socketUser = Context.User;

        var userId = socketUser.Id;
        var displayName = socketUser.DisplayName;
        var avatarHash = socketUser.AvatarHash;

        if (!string.IsNullOrEmpty(userName))
        {
            var dbUser = await casinoDatabaseService.GetProfile(userName);

            if (dbUser is null)
            {
                await ReplyAsync("No profile found");
                return;
            }
            
            var restUser = await Context.Client.Rest.GetUserAsync(dbUser.UserId);

            userId = restUser.Id;
            displayName = restUser.DisplayName;
            avatarHash = restUser.AvatarHash;
        }
        
        var profile = await casinoDatabaseService.GetProfile(userId);

        if (profile is null)
        {
            await ReplyAsync("No profile found");
            return;
        }

        var url = await GetAvatarUrlAsync(userId, avatarHash!);

        var embed = new EmbedBuilder()
            .WithColor(0x2ECC71)
            .WithAuthor(
                displayName,
                iconUrl: url)
            .AddField("Balance", $"**$ {profile.Balance:N2}**", true)
            .AddField("Wheelspins", $"**{profile.WheelSpinsCount}**", true)
            .AddField("Blackjack rounds ",
                $"**{profile.BlackjackRounds}** played / **{profile.BlackjackRoundsWon}** won", true)
            .AddField("Roulette rounds ", $"**{profile.RouletteRounds}** played / **{profile.RouletteRoundsWon}** won", true)
            .AddField("Blackjack winnings ", $"**$ {profile.BlackjackWinnings}**", true)
            .AddField("Roulette winnings ", $"**$ {profile.RouletteWinnings}**", true)
            .WithFooter("Casino")
            .WithCurrentTimestamp()
            .Build();
        
        await ReplyAsync(embeds:
        [
            embed
        ]);
    }
    
    private async Task<string?> GetAvatarUrlAsync(
        ulong userId,
        string avatarHash,
        int size = 160)
    {
        var formats = new[]
        {
            "webp",
            "png",
            "jpg"
        };

        foreach (var format in formats)
        {
            var url = $"{Context.Client.Config.MediaUrl}/avatars/{userId}/{avatarHash}.{format}?size={size}&animated=false";

            var response = await Context.Rest.MakeFluxerApiRequestRawAsync(
                HttpMethod.Get,
                url);

            if (response == HttpStatusCode.OK)
            {
                return url;
            }
        }

        return Context.User.GetDefaultAvatarUrl();
    }
}