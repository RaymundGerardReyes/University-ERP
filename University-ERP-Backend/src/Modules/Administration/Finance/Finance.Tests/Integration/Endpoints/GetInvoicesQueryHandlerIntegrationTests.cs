namespace Finance.Tests.Integration;

using System;
using System.Threading;
using System.Threading.Tasks;
using Finance.Application.Features.GetInvoices;
using Finance.Domain.Aggregates;
using Finance.Infrastructure.Persistence;
using Finance.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

public sealed class GetInvoicesQueryHandlerIntegrationTests
{
    [Fact]
    public async Task GetInvoices_ReadsPersistedBillings_NormalizesStatuses_AndFiltersByTerm()
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_GetInvoices_{Guid.NewGuid()}")
            .Options;

        await using var db = new FinanceDbContext(options);
        var repo = new StudentBillingRepository(db);

        var fallUnpaid = StudentBilling.IssueInvoice(Guid.NewGuid(), 2000m, "Fall Tuition", "TERM-FALL-2026", new DateTime(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc)).Value;
        var fallCleared = StudentBilling.IssueInvoice(Guid.NewGuid(), 1500m, "Fall Dorm", "TERM-FALL-2026", new DateTime(2026, 10, 20, 0, 0, 0, DateTimeKind.Utc)).Value;
        fallCleared.ProcessPayment(1500m);
        fallCleared.ClearBalance();

        var springPartial = StudentBilling.IssueInvoice(Guid.NewGuid(), 2500m, "Spring Tuition", "TERM-SPRING-2027", new DateTime(2027, 2, 10, 0, 0, 0, DateTimeKind.Utc)).Value;
        springPartial.ProcessPayment(1000m);

        await repo.AddAsync(fallUnpaid);
        await repo.AddAsync(fallCleared);
        await repo.AddAsync(springPartial);

        var handler = new GetInvoicesQueryHandler(repo);

        var fallResult = await handler.Handle(new GetInvoicesQuery("TERM-FALL-2026"), CancellationToken.None);
        fallResult.IsSuccess.Should().BeTrue();
        fallResult.Value.Should().HaveCount(2);
        fallResult.Value.Should().Contain(i => i.InvoiceId == fallUnpaid.Id.ToString() && i.Status == "UNPAID" && i.AmountDue == 2000m);
        fallResult.Value.Should().Contain(i => i.InvoiceId == fallCleared.Id.ToString() && i.Status == "PAID" && i.AmountPaid == 1500m);

        var springResult = await handler.Handle(new GetInvoicesQuery("TERM-SPRING-2027"), CancellationToken.None);
        springResult.IsSuccess.Should().BeTrue();
        springResult.Value.Should().ContainSingle(i => i.InvoiceId == springPartial.Id.ToString() && i.Status == "PARTIAL");
    }
}
