namespace starlineChangerBackend.Services;

public sealed class RoomCleanupService(RoomStore store, ILogger<RoomCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan MaxRoomIdle = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var removed = store.RemoveIdleRooms(MaxRoomIdle);
                if (removed > 0)
                {
                    logger.LogInformation("Removed {Count} idle room(s) inactive for more than {Hours} hours.",
                        removed, MaxRoomIdle.TotalHours);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }
}
