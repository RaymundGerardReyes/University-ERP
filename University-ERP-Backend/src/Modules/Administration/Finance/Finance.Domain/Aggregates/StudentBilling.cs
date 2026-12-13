namespace Finance.Domain.Aggregates;

using SharedKernel.Domain.Primitives;
using System;

public sealed class StudentBilling : AggregateRoot<Guid>
{
    public Guid StudentId { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public DateTime IssuedOnUtc { get; private set; }
    public string TermId { get; private set; } = "TERM-FALL-2026";
    public bool IsFinalized { get; private set; }
    public DateTime? FinalizedOnUtc { get; private set; }
    public DateTime DueDateUtc { get; private set; }

    private StudentBilling() { }

    private StudentBilling(
        Guid id,
        Guid studentId,
        decimal amount,
        string description,
        string termId = "TERM-FALL-2026",
        DateTime? dueDateUtc = null) : base(id)
    {
        var issuedOnUtc = DateTime.UtcNow;
        StudentId = studentId;
        TotalAmount = amount;
        PaidAmount = 0m;
        Description = description;
        Status = "Unpaid";
        IssuedOnUtc = issuedOnUtc;
        TermId = string.IsNullOrWhiteSpace(termId) ? "TERM-FALL-2026" : termId.Trim();
        IsFinalized = false;
        FinalizedOnUtc = null;
        DueDateUtc = dueDateUtc.HasValue ? NormalizeUtc(dueDateUtc.Value) : issuedOnUtc.AddDays(30);
    }

    private static DateTime NormalizeUtc(DateTime value) =>
        value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

    public static Result<StudentBilling> IssueInvoice(Guid studentId, decimal amount, string description)
        => IssueInvoice(studentId, amount, description, "TERM-FALL-2026", null);

    public static Result<StudentBilling> IssueInvoice(
        Guid studentId,
        decimal amount,
        string description,
        string termId,
        DateTime? dueDateUtc = null)
    {
        if (amount <= 0)
            return Result<StudentBilling>.Failure(new Error("Finance.InvalidAmount", "Invoice amount must be greater than zero."));

        if (string.IsNullOrWhiteSpace(description))
            return Result<StudentBilling>.Failure(new Error("Finance.InvalidDescription", "Invoice description is required."));

        DateTime? normalizedDueDateUtc = dueDateUtc.HasValue ? NormalizeUtc(dueDateUtc.Value) : null;
        return Result<StudentBilling>.Success(new StudentBilling(Guid.NewGuid(), studentId, amount, description, termId, normalizedDueDateUtc));
    }

    public Result<bool> FinalizeAssessment()
    {
        if (TotalAmount <= 0m)
            return Result<bool>.Failure(new Error("Finance.InvalidAmount", "Cannot finalize an assessment with zero or negative amount."));
        if (IsFinalized)
            return Result<bool>.Failure(new Error("Finance.AlreadyFinalized", "Assessment has already been finalized."));

        IsFinalized = true;
        FinalizedOnUtc = DateTime.UtcNow;
        return Result<bool>.Success(true);
    }

    public Result<bool> AssessTuition(decimal amount)
    {
        if (Status == "Cleared") return Result<bool>.Failure(new Error("Finance.AlreadyCleared", "Cannot assess tuition on a cleared ledger."));
        TotalAmount += amount;
        return Result<bool>.Success(true);
    }

    public Result<bool> ApplyScholarship(decimal deduction, string grantType)
    {
        if (Status == "Cleared") return Result<bool>.Failure(new Error("Finance.AlreadyCleared", "Cannot apply scholarship to a cleared ledger."));
        if (deduction <= 0m) return Result<bool>.Failure(new Error("Finance.InvalidDeduction", "Scholarship deduction must be greater than zero."));
        if (string.IsNullOrWhiteSpace(grantType)) return Result<bool>.Failure(new Error("Finance.InvalidGrantType", "Grant type is required."));
        if (deduction > TotalAmount - PaidAmount) return Result<bool>.Failure(new Error("Finance.InvalidDeduction", "Scholarship deduction exceeds remaining balance."));

        TotalAmount -= deduction;
        Description += $" | Grant Applied: {grantType}";
        if (TotalAmount <= PaidAmount)
        {
            Status = "PAID";
        }
        return Result<bool>.Success(true);
    }

    public Result<bool> ProcessPayment(decimal amount)
    {
        if (amount <= 0) return Result<bool>.Failure(new Error("Finance.InvalidPayment", "Payment amount must be greater than zero."));

        PaidAmount += amount;
        if (PaidAmount >= TotalAmount)
        {
            Status = "FullyPaid";
        }
        else
        {
            Status = "PartiallyPaid";
        }
        return Result<bool>.Success(true);
    }

    public Result<bool> RecordPayment(decimal amount, string? paymentReference = null)
    {
        if (!string.IsNullOrWhiteSpace(paymentReference))
        {
            var refMarker = $"[REF:{paymentReference}]";
            if (Description.Contains(refMarker, StringComparison.Ordinal))
            {
                return Result<bool>.Success(true);
            }
            Description += $" | {refMarker}";
        }

        PaidAmount += amount;

        if (PaidAmount >= TotalAmount)
        {
            Status = "PAID";
        }
        else if (PaidAmount > 0)
        {
            Status = "PARTIAL";
        }

        return Result<bool>.Success(true);
    }

    public Result<bool> AdjustTuition(decimal adjustmentAmount, string reason)
    {
        TotalAmount += adjustmentAmount;
        Description += $" | Adjustment: {reason}";

        if (TotalAmount <= 0)
        {
            TotalAmount = 0;
            Status = "PAID";
        }
        else if (PaidAmount >= TotalAmount)
        {
            Status = "PAID";
        }
        else if (PaidAmount > 0)
        {
            Status = "PARTIAL";
        }
        else
        {
            Status = "UNPAID";
        }

        return Result<bool>.Success(true);
    }

    public Result<bool> ClearBalance()
    {
        if (PaidAmount < TotalAmount) return Result<bool>.Failure(new Error("Finance.BalanceRemaining", "Cannot clear balance. Ledger has outstanding debt."));
        Status = "Cleared";
        return Result<bool>.Success(true);
    }

    public Result<bool> ClearForEnrollment()
    {
        if (PaidAmount < TotalAmount)
            return Result<bool>.Failure(new Error("Finance.BalanceRemaining", "Cannot grant enrollment clearance. Ledger has outstanding debt."));
        Status = "Cleared";
        return Result<bool>.Success(true);
    }
}
