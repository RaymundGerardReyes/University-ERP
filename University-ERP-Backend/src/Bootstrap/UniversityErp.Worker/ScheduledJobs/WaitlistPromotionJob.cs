namespace UniversityErp.Worker.ScheduledJobs;

public sealed class WaitlistPromotionJob(ILogger<WaitlistPromotionJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        logger.LogInformation("WaitlistPromotionJob scheduled every {IntervalMinutes} minutes.", Interval.TotalMinutes);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            logger.LogInformation("WaitlistPromotionJob tick at {UtcNow}: scanning pending waitlist entries.", DateTime.UtcNow);
        }
    }
}
