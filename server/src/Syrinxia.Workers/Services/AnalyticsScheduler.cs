using Syrinxia.Messages;
using Wolverine;

namespace Syrinxia.Workers.Services;

/// <summary>Periodically enqueues RefreshAnalyticsCommand to the local Wolverine queue.</summary>
public partial class AnalyticsScheduler(IMessageBus bus, IConfiguration config, ILogger<AnalyticsScheduler> logger)
    : BackgroundService
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to publish RefreshAnalyticsCommand")]
    private static partial void LogPublishError(ILogger logger, Exception ex);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = config.GetValue<int>("Analytics:RefreshIntervalSeconds", 60);
        var interval = TimeSpan.FromSeconds(intervalSeconds);

        // Brief delay so Wolverine finishes initializing before first publish
        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

        await TryPublishAsync();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            await TryPublishAsync();
        }
    }

    private async Task TryPublishAsync()
    {
        try
        {
            await bus.PublishAsync(new RefreshAnalyticsCommand());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogPublishError(logger, ex);
        }
    }
}
