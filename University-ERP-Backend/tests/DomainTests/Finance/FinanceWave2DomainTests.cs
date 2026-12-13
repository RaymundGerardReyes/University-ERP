namespace UniversityErp.Tests.Domain;

using System;
using Finance.Domain.Aggregates;
using FluentAssertions;
using Xunit;

public sealed class FinanceWave2DomainTests
{
    [Fact]
    public void PayrollDisbursement_RecordBatch_EnforcesInvariants_AndMarksDisbursedOnce()
    {
        PayrollDisbursement.RecordBatch(Guid.NewGuid(), Guid.Empty, 1, 5000m, "2026-10")
            .Error.Code.Should().Be("Finance.InvalidPayrollBatch");

        PayrollDisbursement.RecordBatch(Guid.NewGuid(), Guid.NewGuid(), 0, 5000m, "2026-10")
            .Error.Code.Should().Be("Finance.InvalidEmployeeCount");

        PayrollDisbursement.RecordBatch(Guid.NewGuid(), Guid.NewGuid(), 2, 0m, "2026-10")
            .Error.Code.Should().Be("Finance.InvalidAmount");

        PayrollDisbursement.RecordBatch(Guid.NewGuid(), Guid.NewGuid(), 2, 5000m, " ")
            .Error.Code.Should().Be("Finance.InvalidPayPeriod");

        var batchId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var created = PayrollDisbursement.RecordBatch(eventId, batchId, 3, 15000m, "2026-10");

        created.IsSuccess.Should().BeTrue();
        created.Value.PayrollBatchId.Should().Be(batchId);
        created.Value.EventId.Should().Be(eventId);
        created.Value.Status.Should().Be("Recorded");

        created.Value.MarkDisbursed(" ").Error.Code.Should().Be("Finance.InvalidReference");

        var disbursed = created.Value.MarkDisbursed("TX-PAY-2026-001");
        disbursed.IsSuccess.Should().BeTrue();
        created.Value.Status.Should().Be("Disbursed");
        created.Value.TransactionReference.Should().Be("TX-PAY-2026-001");
        created.Value.DisbursedOnUtc.Should().NotBeNull();

        created.Value.MarkDisbursed("TX-PAY-2026-002").Error.Code.Should().Be("Finance.AlreadyDisbursed");
    }

    [Fact]
    public void DepartmentBudget_CreateAndRecordExpenditure_TransitionsStatusAcrossThresholds()
    {
        DepartmentBudget.Create("", "Computer Science", "FY2026-2027", 1000m)
            .Error.Code.Should().Be("Finance.InvalidBudgetDetails");

        DepartmentBudget.Create("CS-DEPT", "Computer Science", "FY2026-2027", 0m)
            .Error.Code.Should().Be("Finance.InvalidAmount");

        var budgetResult = DepartmentBudget.Create("CS-DEPT", "Computer Science", "FY2026-2027", 1000m, "BDG-TEST-1");
        budgetResult.IsSuccess.Should().BeTrue();
        var budget = budgetResult.Value;
        budget.BudgetCode.Should().Be("BDG-TEST-1");
        budget.Status.Should().Be("ON_TRACK");
        budget.RemainingAmount.Should().Be(1000m);

        var lineItem = budget.AddLineItem("Lab Equipment", 1000m);
        lineItem.IsSuccess.Should().BeTrue();
        budget.LineItems.Should().ContainSingle();

        budget.RecordExpenditure(500m, "Lab Equipment").IsSuccess.Should().BeTrue();
        budget.Status.Should().Be("ON_TRACK");
        budget.RemainingAmount.Should().Be(500m);

        budget.RecordExpenditure(350m, "Lab Equipment").IsSuccess.Should().BeTrue();
        budget.Status.Should().Be("NEAR_LIMIT");
        budget.RemainingAmount.Should().Be(150m);

        budget.RecordExpenditure(200m, "Lab Equipment").IsSuccess.Should().BeTrue();
        budget.Status.Should().Be("OVER_BUDGET");
        budget.RemainingAmount.Should().Be(-50m);
    }

    [Fact]
    public void StudentBilling_Wave2Invariants_EnforceScholarshipAndFinalizationGuards()
    {
        var billing = StudentBilling.IssueInvoice(
            Guid.NewGuid(),
            4000m,
            "Fall 2026 Tuition",
            "TERM-FALL-2026",
            new DateTime(2026, 10, 31, 0, 0, 0, DateTimeKind.Utc)).Value;

        billing.TermId.Should().Be("TERM-FALL-2026");
        billing.IsFinalized.Should().BeFalse();
        billing.FinalizedOnUtc.Should().BeNull();

        billing.ApplyScholarship(0m, "Merit").Error.Code.Should().Be("Finance.InvalidDeduction");
        billing.ApplyScholarship(500m, "   ").Error.Code.Should().Be("Finance.InvalidGrantType");

        var finalizeFirst = billing.FinalizeAssessment();
        finalizeFirst.IsSuccess.Should().BeTrue();
        billing.IsFinalized.Should().BeTrue();
        billing.FinalizedOnUtc.Should().NotBeNull();

        var finalizeRepeat = billing.FinalizeAssessment();
        finalizeRepeat.IsFailure.Should().BeTrue();
        finalizeRepeat.Error.Code.Should().Be("Finance.AlreadyFinalized");
    }

    [Fact]
    public void ScholarshipScheme_And_ScholarshipApplication_EnforceValidationAndDecisionStateMachine()
    {
        ScholarshipScheme.Create("", "Grant", "INSTITUTIONAL", "PERCENTAGE", 50m, 3.5m, "Sponsor")
            .Error.Code.Should().Be("Finance.InvalidScholarshipScheme");
        ScholarshipScheme.Create("sch-1", "Grant", "INSTITUTIONAL", "PERCENTAGE", 0m, 3.5m, "Sponsor")
            .Error.Code.Should().Be("Finance.InvalidAmount");
        ScholarshipScheme.Create("sch-1", "Grant", "INSTITUTIONAL", "PERCENTAGE", 50m, -0.5m, "Sponsor")
            .Error.Code.Should().Be("Finance.InvalidGpa");

        var scheme = ScholarshipScheme.Create("sch-1", "Dean's Merit", "INSTITUTIONAL", "PERCENTAGE", 50m, 3.5m, "Academic Affairs");
        scheme.IsSuccess.Should().BeTrue();
        scheme.Value.IsActive.Should().BeTrue();

        ScholarshipApplication.Submit(Guid.Empty, "2026-0001", "Ada", "BSCS", 3, "sch-1", "Dean's Merit", "Sponsor", "PERCENTAGE", 50m, 3.9m, 21, 40000m)
            .Error.Code.Should().Be("Finance.InvalidStudentId");

        var appResult = ScholarshipApplication.Submit(
            Guid.NewGuid(),
            "2026-0001",
            "Ada Lovelace",
            "BSCS",
            3,
            "sch-1",
            "Dean's Merit",
            "Academic Affairs",
            "PERCENTAGE",
            50m,
            3.9m,
            21,
            40000m,
            Guid.NewGuid(),
            "app-test-1");
        appResult.IsSuccess.Should().BeTrue();
        var app = appResult.Value;
        app.Status.Should().Be("SUBMITTED");

        app.Approve(0m).Error.Code.Should().Be("Finance.InvalidDeduction");
        app.Approve(45000m).Error.Code.Should().Be("Finance.InvalidDeduction");

        app.Approve(20000m).IsSuccess.Should().BeTrue();
        app.Status.Should().Be("APPROVED");
        app.AppliedDiscountAmount.Should().Be(20000m);
        app.ReviewedOnUtc.Should().NotBeNull();

        app.Approve(10000m).Error.Code.Should().Be("Finance.ScholarshipAlreadyApproved");
        app.Reject("Changed mind").Error.Code.Should().Be("Finance.ScholarshipAlreadyApproved");

        var secondApp = ScholarshipApplication.Submit(
            Guid.NewGuid(),
            "2026-0002",
            "Grace Hopper",
            "BSCS",
            2,
            "sch-1",
            "Dean's Merit",
            "Academic Affairs",
            "PERCENTAGE",
            50m,
            3.1m,
            18,
            35000m).Value;

        secondApp.Reject("   ").Error.Code.Should().Be("Finance.InvalidRejectionReason");
        secondApp.Reject("GPA below 3.50 threshold").IsSuccess.Should().BeTrue();
        secondApp.Status.Should().Be("REJECTED");
        secondApp.RejectionReason.Should().Be("GPA below 3.50 threshold");

        secondApp.Reject("Duplicate").Error.Code.Should().Be("Finance.ScholarshipAlreadyRejected");
        secondApp.Approve(5000m).Error.Code.Should().Be("Finance.ScholarshipAlreadyRejected");
    }
}
