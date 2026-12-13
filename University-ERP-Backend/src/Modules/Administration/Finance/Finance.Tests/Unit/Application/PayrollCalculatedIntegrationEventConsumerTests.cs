namespace Finance.Tests.Unit.Application;

using System;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Administration;
using Finance.Application.Abstractions;
using Finance.Application.Consumers;
using Finance.Domain.Aggregates;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

public sealed class PayrollCalculatedIntegrationEventConsumerTests
{
    private readonly Mock<IPayrollDisbursementRepository> _repoMock = new();

    [Fact]
    public async Task Handle_WhenNewBatchArrives_PersistsPayrollDisbursement()
    {
        var batchId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByPayrollBatchIdAsync(batchId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PayrollDisbursement?)null);

        var consumer = new PayrollCalculatedIntegrationEventConsumer(
            _repoMock.Object,
            NullLogger<PayrollCalculatedIntegrationEventConsumer>.Instance);

        var evt = new PayrollCalculatedIntegrationEvent(
            eventId,
            DateTime.UtcNow,
            batchId,
            4,
            42500.50m,
            "2026-10");

        await consumer.Handle(evt, CancellationToken.None);

        _repoMock.Verify(
            r => r.AddAsync(
                It.Is<PayrollDisbursement>(d =>
                    d.PayrollBatchId == batchId &&
                    d.EventId == eventId &&
                    d.TotalEmployeesProcessed == 4 &&
                    d.TotalDisbursementAmount == 42500.50m &&
                    d.PayPeriod == "2026-10" &&
                    d.Status == "Recorded"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenDuplicatePayrollBatchArrives_IsIdempotentAndSkipsAdd()
    {
        var batchId = Guid.NewGuid();
        var existing = PayrollDisbursement.RecordBatch(Guid.NewGuid(), batchId, 1, 8500m, "2026-10").Value;
        _repoMock.Setup(r => r.GetByPayrollBatchIdAsync(batchId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var consumer = new PayrollCalculatedIntegrationEventConsumer(
            _repoMock.Object,
            NullLogger<PayrollCalculatedIntegrationEventConsumer>.Instance);

        await consumer.Handle(
            new PayrollCalculatedIntegrationEvent(Guid.NewGuid(), DateTime.UtcNow, batchId, 1, 8500m, "2026-10"),
            CancellationToken.None);

        _repoMock.Verify(r => r.AddAsync(It.IsAny<PayrollDisbursement>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenDomainInvariantFails_LogsAndReturnsWithoutThrowing()
    {
        var batchId = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByPayrollBatchIdAsync(batchId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PayrollDisbursement?)null);

        var consumer = new PayrollCalculatedIntegrationEventConsumer(
            _repoMock.Object,
            NullLogger<PayrollCalculatedIntegrationEventConsumer>.Instance);

        var invalidEvt = new PayrollCalculatedIntegrationEvent(
            Guid.NewGuid(),
            DateTime.UtcNow,
            batchId,
            1,
            0m,
            "2026-10");

        var act = () => consumer.Handle(invalidEvt, CancellationToken.None);

        await act.Should().NotThrowAsync();
        _repoMock.Verify(r => r.AddAsync(It.IsAny<PayrollDisbursement>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
