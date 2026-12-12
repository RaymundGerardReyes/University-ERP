namespace UniversityErp.Tests.EndToEnd;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Academic;
using Finance.Application.Consumers;
using Finance.Application.Features.StudentBilling.AdjustTuition;
using Finance.Domain.Aggregates;
using Finance.Infrastructure.Persistence;
using Finance.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Notification.Application.Abstractions;
using Notification.Application.Consumers;
using Notification.Application.Features.SendNotification;
using Notification.Domain.Aggregates;
using Xunit;

[Trait("Category", "EndToEnd")]
public sealed class CourseDropToRefundAndWaitlistFlow
{
    [Fact]
    public async Task CourseDroppedAndWaitlistPromotedEvents_AutoRefundFinanceLedger_AndDispatchNotification_EndToEnd()
    {
        var dbId = Guid.NewGuid().ToString();
        var financeDb = new FinanceDbContext(new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_DropFlow_{dbId}").Options);
        var billingRepo = new StudentBillingRepository(financeDb);
        var notificationRepo = new InMemoryNotificationRepository();

        var droppingStudentGuid = Guid.NewGuid();
        var waitlistedStudentId = Guid.NewGuid().ToString();
        const string termId = "TERM-2026-FALL";
        const string sectionId = "SEC-CS201-A";

        // Seed Finance billing for dropping student
        var billing = StudentBilling.IssueInvoice(droppingStudentGuid, 1200.00m, "Fall Tuition").Value;
        await billingRepo.AddAsync(billing);

        var adjustHandler = new AdjustTuitionCommandHandler(billingRepo);
        var sendNotificationHandler = new SendNotificationCommandHandler(notificationRepo);

        var sender = new TestSender(async (req, ct) =>
        {
            if (req is AdjustTuitionCommand adjustCmd)
                return await adjustHandler.Handle(adjustCmd, ct);
            if (req is SendNotificationCommand notifyCmd)
                return await sendNotificationHandler.Handle(notifyCmd, ct);
            return null;
        });

        var publishedEvents = new List<object>();
        var publisher = new TestPublisher(publishedEvents, async (evt, ct) =>
        {
            if (evt is CourseDroppedIntegrationEvent droppedEvt)
            {
                await new CourseDroppedIntegrationEventConsumer(
                    sender, NullLogger<CourseDroppedIntegrationEventConsumer>.Instance)
                    .Handle(droppedEvt, ct);
            }
            else if (evt is WaitlistPromotedIntegrationEvent promotedEvt)
            {
                await new WaitlistPromotedIntegrationEventConsumer(sender)
                    .Handle(promotedEvt, ct);
            }
        });

        // ACT 1: Publish CourseDroppedIntegrationEvent -> triggers Finance auto-refund (-400.00m)
        await publisher.Publish(new CourseDroppedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, droppingStudentGuid.ToString(), sectionId, termId), CancellationToken.None);

        // ACT 2: Publish WaitlistPromotedIntegrationEvent -> triggers Platform Notification
        await publisher.Publish(new WaitlistPromotedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, waitlistedStudentId, "CS-201"), CancellationToken.None);

        // ASSERT 1: Finance ledger auto-credited by -400.00m
        var updatedBilling = await billingRepo.GetByStudentIdAsync(droppingStudentGuid);
        updatedBilling!.TotalAmount.Should().Be(800.00m);
        updatedBilling.Status.Should().Be("UNPAID");
        updatedBilling.Description.Should().Contain(sectionId);

        // ASSERT 2: Notification persisted for promoted student
        notificationRepo.Messages.Should().ContainSingle(m =>
            m.RecipientId == waitlistedStudentId &&
            m.Channel == "Email" &&
            m.Status == "Pending" &&
            m.ContentTemplate.Contains("CS-201"));
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_CourseDropRefundExceedingBalance_ClampsToZeroAndMarksPaid()
    {
        var dbId = Guid.NewGuid().ToString();
        var financeDb = new FinanceDbContext(new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_DropClamp_{dbId}").Options);
        var billingRepo = new StudentBillingRepository(financeDb);

        var studentGuid = Guid.NewGuid();
        var billing = StudentBilling.IssueInvoice(studentGuid, 250.00m, "Partial Lab Fee").Value;
        await billingRepo.AddAsync(billing);

        var adjustHandler = new AdjustTuitionCommandHandler(billingRepo);
        var sender = new TestSender(async (req, ct) =>
            req is AdjustTuitionCommand cmd ? await adjustHandler.Handle(cmd, ct) : null);

        await new CourseDroppedIntegrationEventConsumer(
            sender, NullLogger<CourseDroppedIntegrationEventConsumer>.Instance)
            .Handle(new CourseDroppedIntegrationEvent(
                Guid.NewGuid(), DateTime.UtcNow, studentGuid.ToString(), "SEC-LAB-1", "TERM-2026-FALL"), CancellationToken.None);

        var updated = await billingRepo.GetByStudentIdAsync(studentGuid);
        updated!.TotalAmount.Should().Be(0m);
        updated.Status.Should().Be("PAID");
    }

    private sealed class InMemoryNotificationRepository : INotificationRepository
    {
        public List<NotificationMessage> Messages { get; } = new();
        public Task AddAsync(NotificationMessage notification, CancellationToken ct)
        {
            Messages.Add(notification);
            return Task.CompletedTask;
        }
    }
}
