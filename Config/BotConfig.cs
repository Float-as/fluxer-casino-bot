namespace CasinoBot.Config;

public class BotConfig
{
    public bool UseRateLimiting { get; set; } = true;
    public string BotToken { get; set; } = string.Empty;
    public string FluxerApi { get; set; } = string.Empty;
    public string FluxerGateway { get; set; } = string.Empty;
    public ulong GuildId { get; set; } = 0;
}