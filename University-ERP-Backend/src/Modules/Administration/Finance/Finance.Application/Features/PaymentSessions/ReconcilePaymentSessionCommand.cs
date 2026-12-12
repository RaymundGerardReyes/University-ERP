namespace Finance.Application.Features.PaymentSessions;

using MediatR;
using SharedKernel.Domain.Primitives;
using Finance.Application.Abstractions;
using Contracts.IntegrationEvents.Administration;
using System.Threading;
using System.Threading.Tasks;
using System;

public sealed record ReconcilePaymentSessionCommand(string SessionId, string CashierId, string Remarks) : IRequest<Result<bool>>;

public sealed class ReconcilePaymentSessionCommandHandler : IRequestHandler<ReconcilePaymentSessionCommand, Result<bool>>
{
    private readonly IPaymentSessionRepository _sessionRepository;
    private readonly IStudentBillingRepository _billingRepository;
    private readonly IPublisher _publisher;

    public ReconcilePaymentSessionCommandHandler(
        IPaymentSessionRepository sessionRepository,
        IStudentBillingRepository billingRepository,
        IPublisher publisher)
    {
        _sessionRepository = sessionRepository;
        _billingRepository = billingRepository;
        _publisher = publisher;
    }

    public async Task<Result<bool>> Handle(ReconcilePaymentSessionCommand request, CancellationToken cancellationToken)
    {
        var session = await _sessionRepository.GetBySessionIdAsync(request.SessionId, cancellationToken);
        if (session == null)
            return Result<bool>.Failure(new Error("Finance.SessionNotFound", "Payment session not found."));

        var reconcileResult = session.Reconcile(request.CashierId, request.Remarks);
        if (reconcileResult.IsFailure)
            return reconcileResult;

        string manualReference = $"MANUAL-REC-{request.CashierId}-{DateTime.UtcNow.Ticks}";

        if (Guid.TryParse(session.InvoiceId, out Guid billingId))
        {
            var billing = await _billingRepository.GetByIdAsync(billingId, cancellationToken);
            if (billing != null)
            {
                billing.RecordPayment(session.Amount, manualReference);
                await _billingRepository.UpdateAsync(billing, cancellationToken);
            }
        }

        await _sessionRepository.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(session.ApplicantId))
        {
            var integrationEvent = new PaymentVerifiedIntegrationEvent(
                Guid.NewGuid(),
                DateTime.UtcNow,
                session.ApplicantId,
                session.InvoiceId,
                session.Amount,
                session.Currency,
                manualReference,
                DateTime.UtcNow
            );

            await _publisher.Publish(integrationEvent, cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}
