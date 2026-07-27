using Fluxer.Net;
using Microsoft.Extensions.Hosting;

namespace CasinoBot.Services
{
    public sealed class BotService(
        FluxerClient client, 
        IGatewayService gatewayService) : IHostedService
    {

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            gatewayService.Register();

            await client.Gateway.ConnectAsync();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}