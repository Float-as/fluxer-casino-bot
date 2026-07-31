using CasinoBot.Commands;
using CasinoBot.Config;
using CasinoBot.Database;
using CasinoBot.Services;
using DotNetEnv;
using Fluxer.Net;
using Fluxer.Net.Commands;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;

Env.Load();

var logLevel = Enum.TryParse(
    Environment.GetEnvironmentVariable("LOG_LEVEL"),
    true,
    out LogEventLevel parsed)
        ? parsed
        : LogEventLevel.Information;

var serilogLogger = new LoggerConfiguration()
    .MinimumLevel.Is(logLevel)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Error)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Error)
    .WriteTo.Console()
    .CreateLogger();

var host = Host.CreateDefaultBuilder(args)
    .UseSerilog(serilogLogger)
    .ConfigureAppConfiguration((context, config) =>
    {
        config.AddJsonFile("config.json", optional: false, reloadOnChange: true);
    })
    .ConfigureServices((context, services) =>
    {
        services.AddSingleton(serilogLogger);
        
        services.Configure<BotConfig>(config =>
        {
            var useRateLimiting = Environment.GetEnvironmentVariable("USE_RATE_LIMITING");
            config.UseRateLimiting = !bool.TryParse(useRateLimiting, out var parsedUseRateLimiting) || parsedUseRateLimiting;

            config.GuildId = ulong.TryParse(Environment.GetEnvironmentVariable("GUILD_ID"), out var pid) 
                ? pid 
                : throw new InvalidOperationException("Invalid GUILD_ID");
            
            config.CasinoChannelId = ulong.TryParse(Environment.GetEnvironmentVariable("CASINO_CHANNEL_ID"), out var cid) 
                ? cid 
                : throw new InvalidOperationException("Invalid CASINO_CHANNEL_ID");

            config.BotToken = Environment.GetEnvironmentVariable("BOT_TOKEN")
                ?? throw new InvalidOperationException("BOT_TOKEN missing");

            config.FluxerApi = Environment.GetEnvironmentVariable("FLUXER_API")
                ?? throw new InvalidOperationException("FLUXER_API missing");

            config.FluxerGateway = Environment.GetEnvironmentVariable("FLUXER_GATEWAY")
                ?? throw new InvalidOperationException("FLUXER_GATEWAY missing");
            
            config.FluxerMedia = Environment.GetEnvironmentVariable("FLUXER_MEDIA")
                                   ?? throw new InvalidOperationException("FLUXER_MEDIA missing");
        });
        
        services.AddSingleton<FluxerClient>(provider =>
        {
            var config = provider.GetRequiredService<IOptions<BotConfig>>().Value;

            return new FluxerClient(
                config.BotToken,
                new FluxerConfig
                {
                    GatewaySerilog = serilogLogger,
                    RestSerilog = serilogLogger,
                    EnableRateLimiting = config.UseRateLimiting,
                    FluxerApiBaseUrl = config.FluxerApi,
                    FluxerGatewayUrl = config.FluxerGateway,
                    MediaUrl = config.FluxerMedia
                });
        });
        
        services.AddSingleton<CommandService>(provider => new CommandService(
            logger: serilogLogger,
            services: provider
        ));
        
        services.AddTransient<InfoCommands>();
        services.AddTransient<UtilityCommands>();
        services.AddTransient<GameCommands>();
        
        services.AddDbContextFactory<CasinoDbContext>(options =>
        {
            options.UseSqlite("Data Source=/app/db/casino.db;Cache=Shared;Default Timeout=30",
                sqlite =>
                {
                    sqlite.CommandTimeout(30);
                });
        });
        
        services.AddSingleton<ICasinoDatabaseService, CasinoDatabaseService>();
        services.AddSingleton<IGatewayService, GatewayService>();
        
        services.AddHostedService<BotService>();
    })
    .Build();


var factory = host.Services.GetRequiredService<IDbContextFactory<CasinoDbContext>>();

await using var database = await factory.CreateDbContextAsync();
await database.Database.MigrateAsync();

await host.StartAsync();
await host.WaitForShutdownAsync();


