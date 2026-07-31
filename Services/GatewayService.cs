using CasinoBot.Config;
using Fluxer.Net;
using Fluxer.Net.Commands;
using Fluxer.Net.Gateway.Data;
using Fluxer.Net.Gateway.Data.Guilds;
using Fluxer.Net.Gateway.Data.Messages;
using Fluxer.Net.Rest;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CasinoBot.Services;

public interface IGatewayService
{
    void Register();
}

public class GatewayService(
    FluxerClient client, 
    CommandService commandService,
    IOptions<BotConfig> botConfig,
    ICasinoDatabaseService casinoDatabaseService,
    ILogger<GatewayService> logger) : IGatewayService
{
    public void Register()
    {
        logger.LogDebug("Initializing gateway events: {gatewayUrl}", client.Config.FluxerGatewayUrl);

        client.Gateway.Ready += OnReady;
        client.Gateway.GuildCreate += OnGuildCreated;
        client.Gateway.MessageCreate += HandleMessageCreate;
    }

    private async void OnGuildCreated(GuildGatewayData data)
    {
        var members = new List<GuildMember>();
        var queryParams = new RestClientQueryParams();

        while (true)
        {
            var page = (await client.Rest.GetMembersAsync(data.Id, 1000, null, queryParams))
                .ToList();

            if (page.Count == 0)
                break;

            members.AddRange(page);

            queryParams.Add(QueryParams.After, page.Last().UserId);

            await Task.Delay(200);
        }

        var nonBots = members.Where(x => !x.User.IsBot).ToList();
        
        logger.LogInformation("Ensuring users are created...");
        await casinoDatabaseService.EnsureUsersCreated([.. nonBots]);
        logger.LogInformation("Ensuring no orphaned users...");
        await casinoDatabaseService.DeleteOrphanedUsers([.. nonBots]);
    }

    private async void HandleMessageCreate(MessageGatewayData data)
    {
        try
        {
            if (data.Author.IsBot)
                return;

            if (data.ChannelId != botConfig.Value.CasinoChannelId)
                return;

            if (data.Content?.StartsWith('!') != true) return;
        
            var argPos = 1;
            
            var context = new CommandContext(client, data);
            
            var result = await commandService.ExecuteAsync(context, argPos);
            
            if (!result.IsSuccess)
            {
                logger.LogError(result.Error, "Command failed");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while handling command service creation.");
        }
    }

    private void OnReady(ReadyGatewayData data)
    {
        logger.LogInformation($"Logged in as {data.User.Username}");
    }
}