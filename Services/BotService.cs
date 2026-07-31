using System.Reflection;
using Fluxer.Net;
using Fluxer.Net.Commands;
using Microsoft.Extensions.Hosting;

namespace CasinoBot.Services
{
    public sealed class BotService(
        FluxerClient client, 
        IGatewayService gatewayService,
        CommandService command) : IHostedService
    {

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            gatewayService.Register();
            await command.AddModulesAsync(
                Assembly.GetExecutingAssembly());

            await client.Gateway.ConnectAsync();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}