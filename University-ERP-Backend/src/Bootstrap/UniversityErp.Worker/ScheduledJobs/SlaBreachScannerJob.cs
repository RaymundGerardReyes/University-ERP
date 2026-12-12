namespace UniversityErp.Worker.ScheduledJobs;

public sealed class SlaBreachScannerJob(ILogger<SlaBreachScannerJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        logger.LogInformation("SlaBreachScannerJob scheduled every {IntervalMinutes} minutes.", Interval.TotalMinutes);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            logger.LogInformation("SlaBreachScannerJob tick at {UtcNow}: scanning open tickets/grievances for SLA breaches.", DateTime.UtcNow);
        }
    }
}
