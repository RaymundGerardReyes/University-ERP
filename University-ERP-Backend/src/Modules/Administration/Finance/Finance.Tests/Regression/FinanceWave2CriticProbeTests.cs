namespace Finance.Tests.Regression;

using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Finance.Application.Abstractions;
using Finance.Domain.Aggregates;
using Finance.Infrastructure.Persistence;
using Finance.Infrastructure.Repositories;
using Finance.Presentation.Endpoints;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

[Trait("Category", "Regression")]
public sealed class FinanceWave2CriticProbeTests
{
    private static ServiceProvider BuildProvider(string dbName)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<FinanceDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IStudentBillingRepository, StudentBillingRepository>();
        services.AddScoped<ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<IPaymentSessionRepository, PaymentSessionRepository>();
        services.AddScoped<IPayrollDisbursementRepository, PayrollDisbursementRepository>();
        services.AddScoped<IDepartmentBudgetRepository, DepartmentBudgetRepository>();
        services.AddScoped<IScholarshipRepository, ScholarshipRepository>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Finance.Application.ModuleRegistration).Assembly));
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task IssueInvoice_WithFrontendDateOnlyDueDate_MustProduceUtcDateTimeForPostgresTimestampTz()
    {
        // Frontend Invoicing.page.tsx sends <input type="date"> string "2026-10-31"
        var jsonPayload = $$"""
        {
          "studentId": "{{Guid.NewGuid()}}",
          "termId": "TERM-FALL-2026",
          "amount": 1200.00,
          "description": "Lab Fee",
          "dueDate": "2026-10-31"
        }
        """;

        var request = JsonSerializer.Deserialize<IssueInvoiceRequest>(
            jsonPayload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        await using var sp = BuildProvider($"Probe_IssueDate_{Guid.NewGuid()}");
        using var scope = sp.CreateScope();
        var endpoint = ActivatorUtilities.CreateInstance<IssueInvoiceEndpoint>(scope.ServiceProvider);
        var billingRepo = scope.ServiceProvider.GetRequiredService<IStudentBillingRepository>();

        var actionResult = await endpoint.IssueInvoice(request, CancellationToken.None);
        actionResult.Should().BeOfType<OkObjectResult>();

        var all = await billingRepo.GetAllAsync();
        var persisted = all.Should().ContainSingle().Subject;

        // Verify Npgsql TIMESTAMPTZ mapping accepts persisted.DueDateUtc
        var npgsqlOptions = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseNpgsql("Host=localhost;Database=university_erp;Username=postgres;Password=postgres")
            .Options;
        await using var npgsqlDb = new FinanceDbContext(npgsqlOptions);
        var mapping = npgsqlDb.GetService<IRelationalTypeMappingSource>()
            .FindMapping(typeof(StudentBilling).GetProperty(nameof(StudentBilling.DueDateUtc))!);

        var act = () => mapping!.GenerateSqlLiteral(persisted.DueDateUtc);
        act.Should().NotThrow("Npgsql TIMESTAMPTZ columns reject DateTimeKind.Unspecified / Local");
        persisted.DueDateUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task ScholarshipsEndpoint_ApplyGrant_WhenStudentHasSettledFeeAndUnpaidTuition_ShouldApplyToUnpaidTuition()
    {
        await using var sp = BuildProvider($"Probe_ApplyGrantMulti_{Guid.NewGuid()}");
        using var scope = sp.CreateScope();
        var billingRepo = scope.ServiceProvider.GetRequiredService<IStudentBillingRepository>();
        var endpoint = ActivatorUtilities.CreateInstance<ScholarshipsEndpoint>(scope.ServiceProvider);

        var studentId = Guid.NewGuid();
        var paidFee = StudentBilling.IssueInvoice(studentId, 50m, "Application Fee").Value;
        paidFee.ProcessPayment(50m);
        paidFee.ClearBalance();
        await billingRepo.AddAsync(paidFee);

        var unpaidTuition = StudentBilling.IssueInvoice(studentId, 4500m, "Fall 2026 Tuition").Value;
        await billingRepo.AddAsync(unpaidTuition);

        var result = await endpoint.ApplyGrant(
            "sch-1",
            new ApplyGrantRequest("sch-1", studentId.ToString(), 500m, "MERIT"),
            CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        var updatedTuition = await billingRepo.GetByIdAsync(unpaidTuition.Id);
        updatedTuition!.TotalAmount.Should().Be(4000m);
    }
}
