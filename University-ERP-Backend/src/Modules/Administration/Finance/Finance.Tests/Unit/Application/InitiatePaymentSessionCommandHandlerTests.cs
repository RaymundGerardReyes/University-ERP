namespace Finance.Tests.Unit.Application;

using System.Threading;
using System.Threading.Tasks;
using Finance.Application.Abstractions;
using Finance.Application.Features.PaymentSessions;
using Finance.Domain.Aggregates;
using FluentAssertions;
using Moq;
using Xunit;

public class InitiatePaymentSessionCommandHandlerTests
{
    private readonly Mock<IPaymentSessionRepository> _repo = new();

    [Fact]
    public async Task Handle_WhenAwaitingPayment_TransitionsToPendingBankConfirmationAndSaves()
    {
        var session = PaymentSession.Create("INV-01", "APP-01", 500m, "Fee").Value;
        _repo.Setup(r => r.GetBySessionIdAsync(session.SessionId, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var handler = new InitiatePaymentSessionCommandHandler(_repo.Object);
        var result = await handler.Handle(new InitiatePaymentSessionCommand(session.SessionId, "idem-1"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("PendingBankConfirmation");
        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAlreadyPendingBankConfirmation_IsIdempotentWithoutExtraWrite()
    {
        var session = PaymentSession.Create("INV-02", "APP-02", 500m, "Fee").Value;
        session.InitiatePayment("idem-1", "gw-1");
        _repo.Setup(r => r.GetBySessionIdAsync(session.SessionId, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var handler = new InitiatePaymentSessionCommandHandler(_repo.Object);
        var result = await handler.Handle(new InitiatePaymentSessionCommand(session.SessionId, "idem-1"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("PendingBankConfirmation");
        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenAlreadyPaid_ReturnsInvalidState()
    {
        var session = PaymentSession.Create("INV-03", "APP-03", 500m, "Fee").Value;
        session.InitiatePayment("idem-1", "gw-1");
        session.ConfirmPayment("bank-1");
        _repo.Setup(r => r.GetBySessionIdAsync(session.SessionId, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var handler = new InitiatePaymentSessionCommandHandler(_repo.Object);
        var result = await handler.Handle(new InitiatePaymentSessionCommand(session.SessionId), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PaymentSession.InvalidState");
    }
}
