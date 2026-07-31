using Fluxer.Net;
using Fluxer.Net.Commands;
using Microsoft.Extensions.Logging;

namespace CasinoBot.Commands;

[Group("casino")]
public class UtilityCommands(
    ILogger<UtilityCommands> logger) : ModuleBase
{
    [Command("clear")]
    [Summary("Clear casino messages")]
    public async Task ClearCommand([Remainder] string howMuch)
    {
        if (Context.User.Id != Context.Guild!.OwnerId)
            return;
        
        if (string.IsNullOrEmpty(howMuch) || !int.TryParse(howMuch, out int amount))
        {
            await ReplyAsync("Invalid amount.");
            return;
        }
        
        var messages = await Context.Rest.GetMessagesAsync(Context.Message.ChannelId, amount);

        await Context.Client.Rest.BulkDeleteMessagesAsync(Context.Message.ChannelId,
            new BulkDeleteMessagesRequest { MessageIds = [.. messages.Select(x => x.Id)] });
    }
}