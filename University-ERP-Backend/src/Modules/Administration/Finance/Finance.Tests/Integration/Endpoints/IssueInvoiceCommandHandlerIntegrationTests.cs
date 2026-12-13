namespace Finance.Tests.Integration;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Administration;
using Finance.Application.Features.IssueInvoice;
using Finance.Infrastructure.Persistence;
using Finance.Infrastructure.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Xunit;

public sealed class IssueInvoiceCommandHandlerIntegrationTests
{
    [Fact]
    public async Task IssueInvoice_PersistsToFinanceDbContext_AndPublishesPostCommitEvent()
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_IssueInvoice_{Guid.NewGuid()}")
            .Options;

        await using var db = new FinanceDbContext(options);
        var repo = new StudentBillingRepository(db);
        var published = new List<object>();
        var publisher = new RecordingPublisher(published);

        var handler = new IssueInvoiceCommandHandler(repo, publisher);
        var studentId = Guid.NewGuid();
        var dueDate = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);
        var command = new IssueInvoiceCommand(studentId, 3250m, "Fall 2026 Matriculation", "TERM-FALL-2026", dueDate);

        var result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();

        var persisted = await repo.GetByIdAsync(result.Value);
        persisted.Should().NotBeNull();
        persisted!.StudentId.Should().Be(studentId);
        persisted.TotalAmount.Should().Be(3250m);
        persisted.TermId.Should().Be("TERM-FALL-2026");
        persisted.DueDateUtc.Date.Should().Be(dueDate.Date);

        published.Should().ContainSingle(e =>
            e is InvoiceIssuedIntegrationEvent &&
            ((InvoiceIssuedIntegrationEvent)e).InvoiceId == result.Value &&
            ((InvoiceIssuedIntegrationEvent)e).Amount == 3250m);
    }

    private sealed class RecordingPublisher(List<object> events) : IPublisher
    {
        public Task Publish(object notification, CancellationToken cancellationToken = default)
        {
            events.Add(notification);
            return Task.CompletedTask;
        }

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            events.Add(notification);
            return Task.CompletedTask;
        }
    }
}
