using UniversityErp.Worker;
using UniversityErp.Worker.ScheduledJobs;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<WaitlistPromotionJob>();
builder.Services.AddHostedService<TermStartBatchInvoicingJob>();
builder.Services.AddHostedService<PayrollMonthlyBatchJob>();
builder.Services.AddHostedService<SlaBreachScannerJob>();

var host = builder.Build();
host.Run();
