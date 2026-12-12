namespace Finance.Tests.Regression;

using Finance.Domain.Aggregates;
using FluentAssertions;
using Xunit;

[Trait("Category", "Regression")]
public class PaymentSessionRegressionTests
{
    [Fact]
    public void Create_RejectsZeroOrNegativeAmount()
    {
        PaymentSession.Create("INV-1", "APP-1", 0m, "Tuition").Error.Code.Should().Be("PaymentSession.InvalidAmount");
        PaymentSession.Create("INV-1", "APP-1", -10m, "Tuition").Error.Code.Should().Be("PaymentSession.InvalidAmount");
    }

    [Fact]
    public void PaidSession_RejectsDuplicateConfirmation_Expiry_Cancellation_Failure_AndReconciliation()
    {
        var session = PaymentSession.Create("INV-1", "APP-1", 500m, "Fee").Value;
        session.InitiatePayment("idem-1", "gw-1").IsSuccess.Should().BeTrue();
        session.ConfirmPayment("BNK-001").IsSuccess.Should().BeTrue();

        session.ConfirmPayment("BNK-002").Error.Code.Should().Be("PaymentSession.DuplicateConfirmation");
        session.Expire().Error.Code.Should().Be("PaymentSession.CannotExpire");
        session.Cancel("Late cancel").Error.Code.Should().Be("PaymentSession.AlreadyPaid");
        session.MarkFailed("Timeout").Error.Code.Should().Be("PaymentSession.AlreadyPaid");
        session.Reconcile("CASHIER-1", "Dup").Error.Code.Should().Be("PaymentSession.AlreadyPaid");
    }

    [Fact]
    public void ExpiredOrCancelledSession_CannotBeConfirmed()
    {
        var expired = PaymentSession.Create("INV-2", "APP-2", 500m, "Fee").Value;
        expired.Expire().IsSuccess.Should().BeTrue();
        expired.ConfirmPayment("BNK-X").Error.Code.Should().Be("PaymentSession.InvalidState");

        var cancelled = PaymentSession.Create("INV-3", "APP-3", 500m, "Fee").Value;
        cancelled.Cancel("User aborted").IsSuccess.Should().BeTrue();
        cancelled.ConfirmPayment("BNK-Y").Error.Code.Should().Be("PaymentSession.InvalidState");
    }
}
