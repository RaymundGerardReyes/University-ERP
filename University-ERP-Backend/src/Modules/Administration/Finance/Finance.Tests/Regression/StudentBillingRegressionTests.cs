namespace Finance.Tests.Regression;

using System;
using Finance.Domain.Aggregates;
using FluentAssertions;
using Xunit;

[Trait("Category", "Regression")]
public class StudentBillingRegressionTests
{
    [Fact]
    public void IssueInvoice_RejectsNonPositiveAmount_AndBlankDescription()
    {
        StudentBilling.IssueInvoice(Guid.NewGuid(), 0m, "Tuition").Error.Code.Should().Be("Finance.InvalidAmount");
        StudentBilling.IssueInvoice(Guid.NewGuid(), -50m, "Tuition").Error.Code.Should().Be("Finance.InvalidAmount");
        StudentBilling.IssueInvoice(Guid.NewGuid(), 100m, "   ").Error.Code.Should().Be("Finance.InvalidDescription");
    }

    [Fact]
    public void ClearedLedger_RejectsFurtherTuitionAssessment_AndScholarship()
    {
        var billing = StudentBilling.IssueInvoice(Guid.NewGuid(), 1000m, "Term 1").Value;
        billing.ProcessPayment(1000m).IsSuccess.Should().BeTrue();
        billing.ClearBalance().IsSuccess.Should().BeTrue();

        billing.AssessTuition(200m).Error.Code.Should().Be("Finance.AlreadyCleared");
        billing.ApplyScholarship(100m, "Merit").Error.Code.Should().Be("Finance.AlreadyCleared");
    }

    [Fact]
    public void ClearBalance_AndClearForEnrollment_FailWhenOutstandingDebtExists_AndScholarshipCannotExceedRemainingBalance()
    {
        var billing = StudentBilling.IssueInvoice(Guid.NewGuid(), 1000m, "Term 1").Value;
        billing.ProcessPayment(400m).IsSuccess.Should().BeTrue();

        billing.ClearBalance().Error.Code.Should().Be("Finance.BalanceRemaining");
        billing.ClearForEnrollment().Error.Code.Should().Be("Finance.BalanceRemaining");
        billing.Status.Should().NotBe("Cleared");
        billing.ApplyScholarship(601m, "Grant").Error.Code.Should().Be("Finance.InvalidDeduction");

        billing.ProcessPayment(600m).IsSuccess.Should().BeTrue();
        billing.ClearForEnrollment().IsSuccess.Should().BeTrue();
        billing.Status.Should().Be("Cleared");
    }

    [Fact]
    public void AdjustTuition_ClampsNegativeTotalToZero_AndMarksPaid()
    {
        var billing = StudentBilling.IssueInvoice(Guid.NewGuid(), 300m, "Lab").Value;
        billing.AdjustTuition(-400m, "Course drop refund").IsSuccess.Should().BeTrue();

        billing.TotalAmount.Should().Be(0m);
        billing.Status.Should().Be("PAID");
    }
}
