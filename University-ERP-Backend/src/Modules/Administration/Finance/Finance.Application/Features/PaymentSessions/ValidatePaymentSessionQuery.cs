namespace Finance.Application.Features.PaymentSessions;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Threading;
using System.Threading.Tasks;

public sealed record PaymentSessionDto(
    string SessionId,
    string InvoiceId,
    string ApplicantId,
    decimal Amount,
    string Purpose,
    string Currency,
    DateTime ExpiresAtUtc,
    string Status,
    string? ReturnUrl = null);

public sealed record ValidatePaymentSessionQuery(string SessionId) : IRequest<Result<PaymentSessionDto>>;

public sealed class ValidatePaymentSessionQueryHandler : IRequestHandler<ValidatePaymentSessionQuery, Result<PaymentSessionDto>>
{
    private readonly IPaymentSessionRepository _repository;

    public ValidatePaymentSessionQueryHandler(IPaymentSessionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<PaymentSessionDto>> Handle(ValidatePaymentSessionQuery request, CancellationToken cancellationToken)
    {
        var session = await _repository.GetBySessionIdAsync(request.SessionId, cancellationToken);

        if (session == null)
            return Result<PaymentSessionDto>.Failure(new Error("PaymentSession.NotFound", "Invalid or unrecognized payment session."));

        var dto = new PaymentSessionDto(
            session.SessionId,
            session.InvoiceId,
            session.ApplicantId,
            session.Amount,
            session.Purpose,
            session.Currency,
            session.ExpiresAtUtc,
            session.Status,
            session.ReturnUrl
        );

        return Result<PaymentSessionDto>.Success(dto);
    }
}
