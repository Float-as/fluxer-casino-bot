using Fluxer.Net;
using Fluxer.Net.Commands;
using Fluxer.Net.Gateway.Data;
using Fluxer.Net.Gateway.Data.Guilds;
using Fluxer.Net.Gateway.Data.Messages;
using Fluxer.Net.Rest;
using Microsoft.Extensions.Logging;
using Serilog;

namespace CasinoBot.Services;

public interface IGatewayService
{
    void Register();
}

public class GatewayService(
    FluxerClient client, 
    CommandService commandService,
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
        logger.LogInformation("Ensuring users are created...");

        var members = new List<GuildMember>();

        var queryParams = new RestClientQueryParams()
            .Add(QueryParams.Limit, 1000);

        while (true)
        {
            var page = (await client.Rest.GetMembersAsync(data.Id, queryParams))
                .ToList();

            if (page.Count == 0)
                break;

            members.AddRange(page);

            queryParams.Add(QueryParams.After, page.Last().UserId);

            await Task.Delay(200);
        }
        
        await casinoDatabaseService.EnsureUsersCreated([.. members.Where(x => !x.User.IsBot)]);
        // TODO: Delete orphan users
    }

    private async void HandleMessageCreate(MessageGatewayData data)
    {
        if (data.Author.IsBot)
            return;
        
        int argPos = 0;
        if (data.Content?.StartsWith('!') == true)
        {
            argPos = 1;
            
            var context = new CommandContext(client, data);
            
            var result = await commandService.ExecuteAsync(context, argPos);
            
            if (!result.IsSuccess)
            {
                Log.Warning("Command failed: {Error}", result.Error);
            }
        }
    }

    private void OnReady(ReadyGatewayData data)
    {
        logger.LogInformation($"Logged in as {data.User.Username}");
    }
}