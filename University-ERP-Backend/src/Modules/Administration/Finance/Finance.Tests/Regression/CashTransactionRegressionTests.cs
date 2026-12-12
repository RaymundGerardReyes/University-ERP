namespace Finance.Tests.Regression;

using Finance.Domain.Aggregates;
using FluentAssertions;
using Xunit;

[Trait("Category", "Regression")]
public class CashTransactionRegressionTests
{
    [Fact]
    public void Create_RejectsBlankReference_AndNonPositiveAmount()
    {
        CashTransaction.Create("", 100m).Error.Code.Should().Be("CashTransaction.InvalidReference");
        CashTransaction.Create("REF-1", 0m).Error.Code.Should().Be("CashTransaction.InvalidAmount");
    }

    [Fact]
    public void CompletedOrCancelledTransaction_CannotBeReprocessed()
    {
        var completed = CashTransaction.Create("REF-1", 250m).Value;
        completed.Complete().IsSuccess.Should().BeTrue();
        completed.Complete().Error.Code.Should().Be("CashTransaction.AlreadyProcessed");
        completed.Cancel().Error.Code.Should().Be("CashTransaction.AlreadyProcessed");

        var cancelled = CashTransaction.Create("REF-2", 250m).Value;
        cancelled.Cancel().IsSuccess.Should().BeTrue();
        cancelled.Complete().Error.Code.Should().Be("CashTransaction.AlreadyProcessed");
    }
}
