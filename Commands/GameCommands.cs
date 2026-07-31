using CasinoBot.Models.Entities.Roulette;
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
        
        _ = RunRouletteGameAsync(game, message);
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

        // Betting closed
        /*
        await casinoDatabaseService.UpdateRouletteStatus(
            game.Id,
            RouletteGameStatus.Spinning);
        */
        // await StartSpinAsync(message);
    }

    private EmbedRequest BuildRouletteGameTemplate(RouletteGameStatus status, uint seconds, uint players, decimal totalBets)
    {
        return new EmbedBuilder()
            .WithColor(0x2ECC71)
            .WithAuthor(
                Context.Gateway.CurrentUser!.DisplayName,
                iconUrl: Context.Gateway.CurrentUser.GetAvatarUrl())
            .WithTitle("Roulette")
            .WithDescription(GetRouletteGameTemplate(status, seconds,players,totalBets))
            .AddField(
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
                `!cr bet <type> <amount>`

                Examples:
                `!cr bet red 100`
                `!cr bet number 17 50`
                """,
                inline: false)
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

                Place your bets before the wheel starts spinning.

                ⏱️ Time remaining: **{seconds} seconds**
                🎯 Current players: **{players}**
                💰 Total bets: **$ {bets}**
                """;
    }
}