namespace UniversityErp.Worker.ScheduledJobs;

public sealed class PayrollMonthlyBatchJob(ILogger<PayrollMonthlyBatchJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        logger.LogInformation("PayrollMonthlyBatchJob scheduled every {IntervalHours} hours.", Interval.TotalHours);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            logger.LogInformation("PayrollMonthlyBatchJob tick at {UtcNow}: checking monthly payroll cycle.", DateTime.UtcNow);
        }
    }
}
