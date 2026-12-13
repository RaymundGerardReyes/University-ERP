namespace Finance.Application.Consumers;

using Contracts.IntegrationEvents.Administration;
using Finance.Application.Abstractions;
using Finance.Domain.Aggregates;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;

public sealed class PayrollCalculatedIntegrationEventConsumer : INotificationHandler<PayrollCalculatedIntegrationEvent>
{
    private readonly IPayrollDisbursementRepository _repository;
    private readonly ILogger<PayrollCalculatedIntegrationEventConsumer> _logger;

    public PayrollCalculatedIntegrationEventConsumer(
        IPayrollDisbursementRepository repository,
        ILogger<PayrollCalculatedIntegrationEventConsumer> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task Handle(PayrollCalculatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByPayrollBatchIdAsync(notification.PayrollBatchId, cancellationToken);
        if (existing is not null)
        {
            _logger.LogInformation(
                "PayrollCalculatedIntegrationEvent for PayrollBatchId {PayrollBatchId} already recorded (DisbursementId: {DisbursementId}).",
                notification.PayrollBatchId,
                existing.Id);
            return;
        }

        var disbursementResult = PayrollDisbursement.RecordBatch(
            notification.EventId,
            notification.PayrollBatchId,
            notification.TotalEmployeesProcessed,
            notification.TotalDisbursementAmount,
            notification.PayPeriod);

        if (disbursementResult.IsFailure)
        {
            _logger.LogWarning(
                "Skipping invalid PayrollCalculatedIntegrationEvent for PayrollBatchId {PayrollBatchId}: {ErrorCode} - {ErrorDescription}",
                notification.PayrollBatchId,
                disbursementResult.Error.Code,
                disbursementResult.Error.Description);
            return;
        }

        await _repository.AddAsync(disbursementResult.Value, cancellationToken);

        _logger.LogInformation(
            "Recorded PayrollDisbursement {DisbursementId} for PayrollBatchId {PayrollBatchId} ({Amount} for {Employees} employees, period {PayPeriod}).",
            disbursementResult.Value.Id,
            notification.PayrollBatchId,
            notification.TotalDisbursementAmount,
            notification.TotalEmployeesProcessed,
            notification.PayPeriod);
    }
}
