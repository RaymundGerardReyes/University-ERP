namespace Finance.Tests.Unit.Application;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Finance.Application.Abstractions;
using Finance.Application.Features.GetInvoices;
using Finance.Domain.Aggregates;
using FluentAssertions;
using Moq;
using Xunit;

public class GetInvoicesQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsAlignedInvoiceDtos_WithNormalizedStatusesAndTermFilter()
    {
        var student1 = Guid.NewGuid();
        var student2 = Guid.NewGuid();
        var student3 = Guid.NewGuid();

        var unpaid = StudentBilling.IssueInvoice(student1, 5000m, "Fall Tuition", "TERM-FALL-2026", new DateTime(2026, 10, 31, 0, 0, 0, DateTimeKind.Utc)).Value;
        var partial = StudentBilling.IssueInvoice(student2, 4000m, "Lab Tuition", "TERM-FALL-2026", new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc)).Value;
        partial.ProcessPayment(1500m);

        var paidSpring = StudentBilling.IssueInvoice(student3, 3000m, "Spring Tuition", "TERM-SPRING-2027", new DateTime(2027, 2, 20, 0, 0, 0, DateTimeKind.Utc)).Value;
        paidSpring.ProcessPayment(3000m);

        var repoMock = new Mock<IStudentBillingRepository>();
        repoMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<StudentBilling> { unpaid, partial, paidSpring });

        var handler = new GetInvoicesQueryHandler(repoMock.Object);

        var allResult = await handler.Handle(new GetInvoicesQuery(), CancellationToken.None);
        allResult.IsSuccess.Should().BeTrue();
        allResult.Value.Should().HaveCount(3);
        allResult.Value.Should().Contain(i => i.InvoiceId == unpaid.Id.ToString() && i.AmountDue == 5000m && i.AmountPaid == 0m && i.Status == "UNPAID" && i.DueDate == "2026-10-31");
        allResult.Value.Should().Contain(i => i.InvoiceId == partial.Id.ToString() && i.AmountDue == 4000m && i.AmountPaid == 1500m && i.Status == "PARTIAL" && i.DueDate == "2026-11-15");
        allResult.Value.Should().Contain(i => i.InvoiceId == paidSpring.Id.ToString() && i.AmountDue == 3000m && i.AmountPaid == 3000m && i.Status == "PAID" && i.TermId == "TERM-SPRING-2027");

        var fallResult = await handler.Handle(new GetInvoicesQuery("TERM-FALL-2026"), CancellationToken.None);
        fallResult.IsSuccess.Should().BeTrue();
        fallResult.Value.Should().HaveCount(2);
        fallResult.Value.Should().OnlyContain(i => i.TermId == "TERM-FALL-2026");
    }

    [Fact]
    public async Task Handle_WhenRepositoryIsEmpty_ReturnsEmptyCollection()
    {
        var repoMock = new Mock<IStudentBillingRepository>();
        repoMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<StudentBilling>());

        var handler = new GetInvoicesQueryHandler(repoMock.Object);
        var result = await handler.Handle(new GetInvoicesQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }
}
