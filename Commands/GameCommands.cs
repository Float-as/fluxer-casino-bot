using CasinoBot.Helpers;
using CasinoBot.Models;
using CasinoBot.Models.Entities.Roulette;
using CasinoBot.Models.Roulette;
using CasinoBot.Services;
using Fluxer.Net;
using Fluxer.Net.Commands;
using Fluxer.Net.Rest.Requests;
using Microsoft.Extensions.Logging;

namespace CasinoBot.Commands;

[Group("casino")]
public class GameCommands(
    ILogger<GameCommands> logger,
    ICasinoDatabaseService casinoDatabaseService) : ModuleBase
{
    [Command("r")]
    [Summary("Start roulette game")]
    public async Task StartRouletteCommand()
    {
        var embed = BuildRouletteGameTemplate(RouletteGameStatus.Unknown, 0, 0, 0);

        var message = await ReplyAsync(embeds: [embed]);

        var game = await casinoDatabaseService.CreateRouletteGame(message.Id);
        
        if(game == null)
        {
            await ReplyAsync("Failed to create roulette game. Betting is stopped");
            return;
        }
        
        await RunRouletteGameAsync(game, message);
    }
    
    private async Task RunRouletteGameAsync(RouletteGame game, Message message)
    {
        while (DateTime.UtcNow < game.EndsAt)
        {
            var remaining = game.EndsAt - DateTime.UtcNow;

            var players = await casinoDatabaseService.GetRoulettePlayerCount(game.Id);
            var totalBets = await casinoDatabaseService.GetRouletteTotalBets(game.Id);

            var embed = BuildRouletteGameTemplate(
                game.Status,
                (uint)Math.Ceiling(remaining.TotalSeconds),
                players, 
                totalBets);

            await message.ModifyAsync(req: new UpdateMessageRequest()
            {
                Embeds = [ embed ]
            });

            await Task.Delay(1000);
        }
        
        await casinoDatabaseService.UpdateRouletteStatus(
            game.Id,
            RouletteGameStatus.Spinning);
        
        var winningNumber = await StartSpinAsync(message);

        var bets = await casinoDatabaseService.GetRouletteBets(game.Id);

        var results = new List<RouletteBetResult>();

        foreach (var bet in bets)
        {
            var payout = RouletteHelper.CalculatePayout(
                bet,
                winningNumber);

            results.Add(new RouletteBetResult
            {
                Bet = bet,
                Payout = payout
            });

            if (payout > 0)
            {
                await casinoDatabaseService.AddBalance(
                    bet.UserId,
                    payout + bet.Amount,
                    CasinoGameType.Roulette);
            }
        }
        
        await casinoDatabaseService.FinishRouletteGame(
            game.Id,
            winningNumber);
        
        var resultEmbed = BuildRouletteResultEmbed(
            winningNumber,
            results);

        await message.ModifyAsync(new UpdateMessageRequest
        {
            Embeds = [ resultEmbed ]
        });
    }
    
    private async Task<int> StartSpinAsync(Message message)
    {
        await message.ModifyAsync(new UpdateMessageRequest
        {
            Embeds =
            [
                new EmbedBuilder()
                    .WithColor(0xF1C40F)
                    .WithTitle("🎰 Roulette")
                    .WithDescription("**The wheel is spinning...**")
                    .WithImageUrl($"{Context.Client.Config.MediaUrl}/attachments/{Context.Guild!.Id}/{1532830224910123008}/roulette-spin.gif")
                    .Build()
            ]
        });

        await Task.Delay(TimeSpan.FromSeconds(6));

        int winner = Random.Shared.Next(37);

        var resultEmbed = new EmbedBuilder()
            .WithColor(0x2ECC71)
            .WithTitle("🎰 Roulette")
            .WithDescription(
                $"""
                 ## Winning Number

                 **{winner} {RouletteHelper.GetColorEmoji(winner)}**
                 """)
            .WithCurrentTimestamp()
            .Build();

        await message.ModifyAsync(new UpdateMessageRequest
        {
            Embeds = [resultEmbed]
        });

        return winner;
    }
    
    private EmbedRequest BuildRouletteGameTemplate(RouletteGameStatus status, uint seconds, uint players, decimal totalBets)
    {
        var embed = new EmbedBuilder()
            .WithColor(0x2ECC71)
            .WithAuthor(
                Context.Gateway.CurrentUser!.DisplayName,
                iconUrl: Context.Gateway.CurrentUser.GetAvatarUrl())
            .WithTitle("Roulette")
            .WithDescription(GetRouletteGameTemplate(status, seconds, players, totalBets));

        if (status == RouletteGameStatus.Betting)
        {
            embed.AddField(
                    "Available Bets",
                    """
                    🔴 **Red** — 1:1
                    ⚫ **Black** — 1:1
                    🟢 **Green (0)** — 35:1

                    ⚖️ **Even** — 1:1
                    ⚖️ **Odd** — 1:1

                    ⬇️ **Low (1-18)** — 1:1
                    ⬆️ **High (19-36)** — 1:1

                    🎯 **Single Number** — 35:1

                    📊 **Dozens (1-12 / 13-24 / 25-36)** — 2:1
                    """,
                    inline: false)
                .AddField(
                    "How to Bet",
                    """
                    Use the buttons below or:
                    `!cr bet <type> <amount> <numbers>`

                    Examples:
                    `!cr bet 120 red`
                    `!cr bet 250 number 17,36,12`
                    `!cr bet 250 number 17`
                    `!cr bet 500 dozen1`
                    """,
                    inline: false)
                .WithImageUrl($"{Context.Client.Config.MediaUrl}/attachments/{Context.Guild!.Id}/1532844171440685056/roulette-board.png");
        }

        return embed
            .WithFooter("Roulette Game")
            .WithCurrentTimestamp()
            .Build();
    }

    private string GetRouletteGameTemplate(RouletteGameStatus status ,uint seconds, uint players, decimal bets)
    {
        return $"""
                **{status switch
                {
                    RouletteGameStatus.Betting => "Betting is open!",
                    RouletteGameStatus.Finished => "Game finished!",
                    RouletteGameStatus.Spinning => "Wheel is spinning",
                    _ => "Game was cancelled!"
                }}**

                {status switch
                {
                    RouletteGameStatus.Betting => "Place your bets before the wheel starts spinning.",
                    RouletteGameStatus.Spinning => "The roulette wheel is spinning!",
                    _ => "Game has been cancelled."
                }}

                {(status == RouletteGameStatus.Betting ? $"⏱️ Time remaining: **{seconds} seconds**" : "")}
                🎯 Current players: **{players}**
                💰 Total bets: **$ {bets}**
                """;
    }
    
    private EmbedRequest BuildRouletteResultEmbed(
        int winningNumber,
        List<RouletteBetResult> results)
    {
        var color = RouletteHelper.IsRed(winningNumber)
            ? 0xE74C3C
            : winningNumber == 0
                ? 0x2ECC71
                : 0x1E1E1E;

        var embed = new EmbedBuilder()
            .WithColor(color)
            .WithTitle("🎰 Roulette Result")
            .WithDescription(
                $"""
                 ## Winning Number

                 **{winningNumber} {RouletteHelper.GetColorEmoji(winningNumber)}**
                 """);

        if (results.Count == 0)
        {
            embed.AddField(
                "Bets",
                "No bets placed.",
                false);

            return embed.Build();
        }

        var betsText = string.Join(
            "\n",
            results.Select(x =>
            {
                var status = x.Won
                    ? $"✅ Won **${x.Payout + x.Bet.Amount}**"
                    : "❌ Lost";

                return $"<@{x.Bet.UserId}> — {RouletteHelper.FormatBet(x.Bet)} — {status}";
            }));

        embed.AddField(
            "Placed Bets",
            betsText.Length > 1024
                ? betsText[..1020] + "..."
                : betsText,
            false);

        return embed.Build();
    }
}