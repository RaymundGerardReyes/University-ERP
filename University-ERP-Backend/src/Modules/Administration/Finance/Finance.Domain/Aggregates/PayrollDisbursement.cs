namespace Finance.Domain.Aggregates;

using SharedKernel.Domain.Primitives;
using System;

public sealed class PayrollDisbursement : AggregateRoot<Guid>
{
    public Guid PayrollBatchId { get; private set; }
    public Guid EventId { get; private set; }
    public int TotalEmployeesProcessed { get; private set; }
    public decimal TotalDisbursementAmount { get; private set; }
    public string PayPeriod { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public string? TransactionReference { get; private set; }
    public DateTime RecordedOnUtc { get; private set; }
    public DateTime? DisbursedOnUtc { get; private set; }

    private PayrollDisbursement() { }

    private PayrollDisbursement(
        Guid id,
        Guid eventId,
        Guid payrollBatchId,
        int totalEmployeesProcessed,
        decimal totalDisbursementAmount,
        string payPeriod) : base(id)
    {
        EventId = eventId == Guid.Empty ? Guid.NewGuid() : eventId;
        PayrollBatchId = payrollBatchId;
        TotalEmployeesProcessed = totalEmployeesProcessed;
        TotalDisbursementAmount = totalDisbursementAmount;
        PayPeriod = payPeriod.Trim();
        Status = "Recorded";
        RecordedOnUtc = DateTime.UtcNow;
    }

    public static Result<PayrollDisbursement> RecordBatch(
        Guid eventId,
        Guid payrollBatchId,
        int totalEmployeesProcessed,
        decimal totalDisbursementAmount,
        string payPeriod)
    {
        if (payrollBatchId == Guid.Empty)
            return Result<PayrollDisbursement>.Failure(new Error("Finance.InvalidPayrollBatch", "Payroll batch ID is required."));

        if (totalEmployeesProcessed <= 0)
            return Result<PayrollDisbursement>.Failure(new Error("Finance.InvalidEmployeeCount", "Total employees processed must be greater than zero."));

        if (totalDisbursementAmount <= 0m)
            return Result<PayrollDisbursement>.Failure(new Error("Finance.InvalidAmount", "Total disbursement amount must be greater than zero."));

        if (string.IsNullOrWhiteSpace(payPeriod))
            return Result<PayrollDisbursement>.Failure(new Error("Finance.InvalidPayPeriod", "Pay period is required."));

        return Result<PayrollDisbursement>.Success(new PayrollDisbursement(
            Guid.NewGuid(),
            eventId,
            payrollBatchId,
            totalEmployeesProcessed,
            totalDisbursementAmount,
            payPeriod));
    }

    public Result<bool> MarkDisbursed(string transactionReference)
    {
        if (string.IsNullOrWhiteSpace(transactionReference))
            return Result<bool>.Failure(new Error("Finance.InvalidReference", "Transaction reference is required."));

        if (Status == "Disbursed")
            return Result<bool>.Failure(new Error("Finance.AlreadyDisbursed", "Payroll batch has already been disbursed."));

        Status = "Disbursed";
        TransactionReference = transactionReference.Trim();
        DisbursedOnUtc = DateTime.UtcNow;
        return Result<bool>.Success(true);
    }
}
