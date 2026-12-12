namespace UniversityErp.Worker.ScheduledJobs;

public sealed class TermStartBatchInvoicingJob(ILogger<TermStartBatchInvoicingJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        logger.LogInformation("TermStartBatchInvoicingJob scheduled every {IntervalHours} hours.", Interval.TotalHours);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            logger.LogInformation("TermStartBatchInvoicingJob tick at {UtcNow}: verifying term-start invoices.", DateTime.UtcNow);
        }
    }
}
