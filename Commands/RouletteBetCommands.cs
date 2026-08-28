using CasinoBot.Models.Entities.Roulette;
using CasinoBot.Services;
using Fluxer.Net;
using Fluxer.Net.Commands;
using Fluxer.Net.Rest;
using Microsoft.Extensions.Logging;

namespace CasinoBot.Commands;

[Group("cr")]
public class RouletteBetCommands(
    ILogger<RouletteBetCommands> logger,
    ICasinoDatabaseService casinoDatabaseService) : ModuleBase
{
    [Command("bet")]
    [Summary("Bet for roulette game")]
    public async Task RouletteBetCommand([Remainder] string howMuch, string betType, string betNumbers)
    {
        var user = Context.User;
        var game = await casinoDatabaseService.GetActiveRouletteGame();
        var userBalance = await casinoDatabaseService.GetBalanceAsync(user.Id);

        if (game == null)
        {
            var message = await ReplyAsync("No active roulette game was found to bet on");

            await Task.Delay(5000);

            await message.DeleteAsync();
            return;
        }

        if (game.Status != RouletteGameStatus.Betting)
        {
            var message = await ReplyAsync("Wheel is spinning. No more bets!");

            await Task.Delay(3000);

            await message.DeleteAsync();
            return;
        }
        
        if (string.IsNullOrEmpty(howMuch))
        {
            await ReturnInvalidAmountMessage();
            return;
        }
        
        var easterEggs = new[]
        {
            "Ya broke.",
            "Go to work.",
            "B*tch, please.",
            "Lol, nice try."
        };
                
        string easterEgg = Random.Shared.Next(100) < 5
            ? $" {easterEggs[Random.Shared.Next(easterEggs.Length)]}"
            : "";

        if (decimal.TryParse(howMuch, out decimal amount))
        {
            var embed = new EmbedBuilder()
                .WithColor(0x2ECC71)
                .WithAuthor(
                    user.DisplayName,
                    iconUrl: user.GetAvatarUrl())
                .WithTitle("Roulette")
                .WithDescription("Placed a bet(s)");
            
            if (amount > userBalance)
            {
                var message = await ReplyAsync(
                    $"You don't have that much in balance! {amount} > {userBalance} {easterEgg}");

                await Task.Delay(3000);

                await message.DeleteAsync();

                return;
            }
            
            if (Enum.TryParse<RouletteBetType>(betType, out var parsedBetType))
            {
                switch (parsedBetType)
                {
                    case RouletteBetType.Number:
                        bool success = betNumbers
                            .Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(x => uint.TryParse(x.Trim(), out _))
                            .All(x => x);

                        if (success)
                        {
                            uint[] values = betNumbers
                                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                                .Select(x => uint.Parse(x.Trim()))
                                .ToArray();

                            if (values.Length * amount > userBalance)
                            {
                                var message = await ReplyAsync(
                                    $"You don't have that much in balance! {amount} > {userBalance} {easterEgg}");
                                
                                await Task.Delay(3000);

                                await message.DeleteAsync();

                                return;
                            }
                            
                            foreach (var number in values)
                            {
                                var bet = await casinoDatabaseService.CreateRouletteBet(new RouletteBet()
                                {
                                    GameId = game.Id,
                                    Amount = amount,
                                    BetType = parsedBetType,
                                    Number = number,
                                    UserId = user.Id
                                });

                                if (bet == null) continue;
                                
                                embed.AddField($"Placed {amount} on {number}", false);
                            }

                            await ReplyAsync(embeds: [embed.Build()]);
                        }
                        
                        break;
                    case RouletteBetType.Red:
                    case RouletteBetType.Black:
                    case RouletteBetType.Odd:
                    case RouletteBetType.Even:
                    case RouletteBetType.Low:
                    case RouletteBetType.High:
                    case RouletteBetType.Dozen1:
                    case RouletteBetType.Dozen2:
                    case RouletteBetType.Dozen3:
                    case RouletteBetType.Column1:
                    case RouletteBetType.Column2:
                    case RouletteBetType.Column3:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            else
            {
                var message = await ReplyAsync("Invalid bet type");
            
                await Task.Delay(3000);

                await message.DeleteAsync();
                
                return;
            }
            
            
        }
        else
        {
            await ReturnInvalidAmountMessage();
        }
    }

    private async Task ReturnInvalidAmountMessage()
    {
        var message = await ReplyAsync("Invalid amount.");
            
        await Task.Delay(3000);

        await message.DeleteAsync();
    }
}