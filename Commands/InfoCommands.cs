using CasinoBot.Services;
using Fluxer.Net;
using Fluxer.Net.Commands;
using Fluxer.Net.Commands.Attributes;

namespace CasinoBot.Commands;

public class InfoCommands(ICasinoDatabaseService casinoDatabaseService) : ModuleBase
{
    [Command("balance")]
    [Summary("Check user casino balance")]
    public async Task BalanceCommand()
    {
        var userId = Context.Message.Author.Id;
        
        var balance = casinoDatabaseService.GetBalanceAsync(userId);

        var embed = new EmbedBuilder().WithAuthor(userId.ToString()).WithDescription("Your current balance is " + balance).Build();
        
        await ReplyAsync(embeds:
        [
            embed
        ]);
    }
}