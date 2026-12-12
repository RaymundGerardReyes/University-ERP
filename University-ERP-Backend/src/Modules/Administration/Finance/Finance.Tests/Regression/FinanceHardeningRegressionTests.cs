namespace Finance.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using Finance.Domain.Aggregates;
using Finance.Infrastructure.Persistence;
using Finance.Infrastructure.Repositories;
using Finance.Infrastructure.Services;
using Finance.Presentation.Endpoints;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class FinanceHardeningRegressionTests
{
    [Fact]
    public async Task FinanceBillingApi_DashboardSingleCount_AndClearanceGuards_EnforceInvariants()
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_WaveD1_{Guid.NewGuid()}")
            .Options;

        await using var db = new FinanceDbContext(options);
        var billingRepo = new StudentBillingRepository(db);
        var sessionRepo = new PaymentSessionRepository(db);
        var cashRepo = new CashTransactionRepository(db);

        var studentId = Guid.NewGuid();
        var billing = StudentBilling.IssueInvoice(studentId, 5000m, "Fall 2026 Tuition").Value;
        billing.RecordPayment(2000m, "REF-PARTIAL-1");
        await billingRepo.AddAsync(billing);

        // 1. IFinanceBillingApi returns exact outstanding balance (3000m) and history
        var billingApi = new FinanceBillingApiAdapter(db);
        (await billingApi.GetOutstandingBalanceAsync(studentId)).Should().Be(3000m);
        var history = await billingApi.GetBillingHistoryAsync(studentId);
        history.Should().ContainSingle(h => h.InvoiceId == billing.Id && h.AmountPaid == 2000m);

        // 2. DashboardEndpoint must NOT triple-count PaidAmount + Paid Session + Completed Cash
        var session = PaymentSession.Create($"INV-{billing.Id}", studentId.ToString(), 2000m, "Tuition").Value;
        session.Reconcile("CASHIER", "Paid");
        await sessionRepo.AddAsync(session);
        await sessionRepo.SaveChangesAsync();

        var dashboard = new DashboardEndpoint(sessionRepo, cashRepo, billingRepo);
        var kpiResult = (await dashboard.GetDashboardKpis(CancellationToken.None)).Should().BeOfType<OkObjectResult>().Subject;
        var kpis = kpiResult.Value.Should().BeOfType<FinanceOverviewKpisDto>().Subject;
        kpis.TotalRevenueCollected.Should().Be(2000m, "must not double/triple-count sessions on top of StudentBilling.PaidAmount");

        // 3. ClearanceEndpoint rejects unpaid balance with 400 and unknown candidate with 404
        var clearance = new ClearanceEndpoint(billingRepo);
        (await clearance.ApproveClearance(billing.Id.ToString(), CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();
        (await clearance.ApproveClearance(Guid.NewGuid().ToString(), CancellationToken.None)).Should().BeOfType<NotFoundObjectResult>();

        billing.RecordPayment(3000m, "REF-FINAL-2");
        await billingRepo.UpdateAsync(billing);
        (await clearance.ApproveClearance(billing.Id.ToString(), CancellationToken.None)).Should().BeOfType<OkObjectResult>();
    }
}
