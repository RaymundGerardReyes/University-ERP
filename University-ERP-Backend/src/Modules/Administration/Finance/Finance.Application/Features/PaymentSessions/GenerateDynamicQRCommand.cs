namespace Finance.Application.Features.PaymentSessions;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System.Threading;
using System.Threading.Tasks;

public sealed record GenerateDynamicQRCommand(string SessionId) : IRequest<Result<string>>;

public sealed class GenerateDynamicQRCommandHandler : IRequestHandler<GenerateDynamicQRCommand, Result<string>>
{
    private readonly IPaymentSessionRepository _sessionRepository;
    private readonly IPaymentGatewayService _gatewayService;

    public GenerateDynamicQRCommandHandler(IPaymentSessionRepository sessionRepository, IPaymentGatewayService gatewayService)
    {
        _sessionRepository = sessionRepository;
        _gatewayService = gatewayService;
    }

    public async Task<Result<string>> Handle(GenerateDynamicQRCommand request, CancellationToken cancellationToken)
    {
        var session = await _sessionRepository.GetBySessionIdAsync(request.SessionId, cancellationToken);
        if (session == null)
        {
            return Result<string>.Failure(new Error("PaymentSession.NotFound", "Session not found."));
        }

        if (session.Status != "AwaitingPayment" && session.Status != "PendingBankConfirmation")
        {
            return Result<string>.Failure(new Error("PaymentSession.InvalidState", "Only pending sessions can generate QR codes."));
        }

        // Pure, idempotent read: never mutates DB state inside GET /qr
        var instrumentResult = await _gatewayService.GeneratePaymentInstrumentAsync(
            session.SessionId, session.Amount, session.Currency, cancellationToken);

        if (instrumentResult.IsFailure)
        {
            return Result<string>.Failure(instrumentResult.Error);
        }

        return Result<string>.Success(instrumentResult.Value);
    }
}
