using CasinoBot.Models.Entities.Roulette;
using CasinoBot.Services;
using Fluxer.Net;
using Fluxer.Net.Commands;
using Microsoft.Extensions.Logging;

namespace CasinoBot.Commands;

[Group("cr")]
public class RouletteBetCommands(
    ILogger<RouletteBetCommands> logger,
    ICasinoDatabaseService casinoDatabaseService) : ModuleBase
{
    [Command("bet")]
    [Summary("Bet for roulette game")]
    public async Task ClearCommand([Remainder] string howMuch)
    {
        var game = await casinoDatabaseService.GetActiveRouletteGame();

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
        
        if (string.IsNullOrEmpty(howMuch) || !int.TryParse(howMuch, out int amount))
        {
            var message = await ReplyAsync("Invalid amount.");
            
            await Task.Delay(3000);

            await message.DeleteAsync();
        }
    }
}