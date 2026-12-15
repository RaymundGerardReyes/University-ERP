namespace Finance.Application.Features.PaymentSessions;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Threading;
using System.Threading.Tasks;

public sealed record InitiatePaymentSessionCommand(string SessionId, string? IdempotencyKey = null) : IRequest<Result<string>>;

public sealed class InitiatePaymentSessionCommandHandler : IRequestHandler<InitiatePaymentSessionCommand, Result<string>>
{
    private readonly IPaymentSessionRepository _sessionRepository;

    public InitiatePaymentSessionCommandHandler(IPaymentSessionRepository sessionRepository)
    {
        _sessionRepository = sessionRepository;
    }

    public async Task<Result<string>> Handle(InitiatePaymentSessionCommand request, CancellationToken cancellationToken)
    {
        var session = await _sessionRepository.GetBySessionIdAsync(request.SessionId, cancellationToken);
        if (session == null)
        {
            return Result<string>.Failure(new Error("PaymentSession.NotFound", "Session not found."));
        }

        if (session.Status == "PendingBankConfirmation")
        {
            return Result<string>.Success(session.Status);
        }

        if (session.Status != "AwaitingPayment")
        {
            return Result<string>.Failure(new Error("PaymentSession.InvalidState", "Only awaiting sessions can be initiated."));
        }

        var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? Guid.NewGuid().ToString()
            : request.IdempotencyKey;

        var initResult = session.InitiatePayment(idempotencyKey, "gateway_txn_pending");
        if (initResult.IsFailure)
        {
            return Result<string>.Failure(initResult.Error);
        }

        await _sessionRepository.SaveChangesAsync(cancellationToken);
        return Result<string>.Success(session.Status);
    }
}
