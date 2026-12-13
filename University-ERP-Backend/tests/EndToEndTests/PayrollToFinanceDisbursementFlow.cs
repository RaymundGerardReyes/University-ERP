namespace UniversityErp.Tests.EndToEnd;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Administration;
using Finance.Application.Consumers;
using Finance.Infrastructure.Persistence;
using Finance.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Payroll.Application.Abstractions;
using Payroll.Application.Features.GeneratePayslip;
using Payroll.Domain.Aggregates;
using Xunit;

[Trait("Category", "EndToEnd")]
public sealed class PayrollToFinanceDisbursementFlow
{
    [Fact]
    public async Task GeneratePayslip_PublishesPayrollCalculatedEvent_AndFinanceRecordsIdempotentDisbursement()
    {
        var financeOptions = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_PayrollFlow_{Guid.NewGuid()}")
            .Options;
        await using var financeDb = new FinanceDbContext(financeOptions);
        var disbursementRepo = new PayrollDisbursementRepository(financeDb);
        var payslipRepo = new InMemoryPayslipRepository();

        var publishedEvents = new List<object>();
        var consumer = new PayrollCalculatedIntegrationEventConsumer(
            disbursementRepo,
            NullLogger<PayrollCalculatedIntegrationEventConsumer>.Instance);

        var publisher = new TestPublisher(publishedEvents, async (evt, ct) =>
        {
            if (evt is PayrollCalculatedIntegrationEvent payrollEvt)
            {
                await consumer.Handle(payrollEvt, ct);
            }
        });

        var generateHandler = new GeneratePayslipCommandHandler(payslipRepo, publisher);
        var employeeId = Guid.NewGuid();
        var result = await generateHandler.Handle(
            new GeneratePayslipCommand(employeeId, 9000m, 1500m, 500m, "2026-10"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var payslipId = result.Value;

        publishedEvents.Should().ContainSingle(e => e is PayrollCalculatedIntegrationEvent);
        var persisted = await disbursementRepo.GetByPayrollBatchIdAsync(payslipId);
        persisted.Should().NotBeNull();
        persisted!.TotalDisbursementAmount.Should().Be(10000m);
        persisted.TotalEmployeesProcessed.Should().Be(1);
        persisted.PayPeriod.Should().Be("2026-10");
        persisted.Status.Should().Be("Recorded");

        // Replay the same PayrollCalculatedIntegrationEvent -> must remain idempotent
        var evt = (PayrollCalculatedIntegrationEvent)publishedEvents[0];
        await consumer.Handle(evt, CancellationToken.None);

        var allDisbursements = await disbursementRepo.GetAllAsync();
        allDisbursements.Should().ContainSingle(d => d.PayrollBatchId == payslipId);
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_InvalidPayslipGeneration_DoesNotPublishOrPersistDisbursement()
    {
        var financeOptions = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_PayrollInvalid_{Guid.NewGuid()}")
            .Options;
        await using var financeDb = new FinanceDbContext(financeOptions);
        var disbursementRepo = new PayrollDisbursementRepository(financeDb);
        var payslipRepo = new InMemoryPayslipRepository();

        var publishedEvents = new List<object>();
        var publisher = new TestPublisher(publishedEvents, async (evt, ct) =>
        {
            if (evt is PayrollCalculatedIntegrationEvent payrollEvt)
            {
                await new PayrollCalculatedIntegrationEventConsumer(
                    disbursementRepo,
                    NullLogger<PayrollCalculatedIntegrationEventConsumer>.Instance).Handle(payrollEvt, ct);
            }
        });

        var generateHandler = new GeneratePayslipCommandHandler(payslipRepo, publisher);
        var result = await generateHandler.Handle(
            new GeneratePayslipCommand(Guid.NewGuid(), -100m, 0m, 0m, "2026-10"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        publishedEvents.Should().BeEmpty();
        (await disbursementRepo.GetAllAsync()).Should().BeEmpty();
    }

    private sealed class InMemoryPayslipRepository : IPayslipRepository
    {
        private readonly List<Payslip> _items = new();

        public Task AddAsync(Payslip payslip, CancellationToken cancellationToken = default)
        {
            _items.Add(payslip);
            return Task.CompletedTask;
        }

        public Task<Payslip?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.Find(p => p.Id == id));

        public Task<IReadOnlyList<Payslip>> GetAllAsync(string? payPeriod = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Payslip>>(
                string.IsNullOrWhiteSpace(payPeriod)
                    ? _items.AsReadOnly()
                    : _items.FindAll(p => p.PayPeriod == payPeriod).AsReadOnly());
    }
}
