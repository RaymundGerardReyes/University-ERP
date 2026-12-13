namespace Finance.Domain.Aggregates;

using SharedKernel.Domain.Primitives;
using System;

public sealed class ScholarshipApplication : AggregateRoot<Guid>
{
    public string ApplicationCode { get; private set; } = string.Empty;
    public Guid StudentId { get; private set; }
    public Guid? StudentBillingId { get; private set; }
    public string StudentNumber { get; private set; } = string.Empty;
    public string StudentName { get; private set; } = string.Empty;
    public string Program { get; private set; } = string.Empty;
    public int YearLevel { get; private set; }
    public string SchemeId { get; private set; } = string.Empty;
    public string SchemeName { get; private set; } = string.Empty;
    public string Sponsor { get; private set; } = string.Empty;
    public string DiscountType { get; private set; } = string.Empty;
    public decimal DiscountValue { get; private set; }
    public decimal AppliedDiscountAmount { get; private set; }
    public decimal Gpa { get; private set; }
    public int EnrolledUnits { get; private set; }
    public decimal TuitionFeeTotal { get; private set; }
    public string Status { get; private set; } = "SUBMITTED";
    public string? RejectionReason { get; private set; }
    public DateTime SubmittedOnUtc { get; private set; }
    public DateTime? ReviewedOnUtc { get; private set; }

    private ScholarshipApplication() { }

    private ScholarshipApplication(
        Guid id,
        string applicationCode,
        Guid studentId,
        Guid? studentBillingId,
        string studentNumber,
        string studentName,
        string program,
        int yearLevel,
        string schemeId,
        string schemeName,
        string sponsor,
        string discountType,
        decimal discountValue,
        decimal gpa,
        int enrolledUnits,
        decimal tuitionFeeTotal) : base(id)
    {
        ApplicationCode = applicationCode;
        StudentId = studentId;
        StudentBillingId = studentBillingId;
        StudentNumber = studentNumber.Trim();
        StudentName = studentName.Trim();
        Program = program.Trim();
        YearLevel = yearLevel;
        SchemeId = schemeId.Trim();
        SchemeName = schemeName.Trim();
        Sponsor = sponsor.Trim();
        DiscountType = discountType.Trim();
        DiscountValue = discountValue;
        AppliedDiscountAmount = 0m;
        Gpa = gpa;
        EnrolledUnits = enrolledUnits;
        TuitionFeeTotal = tuitionFeeTotal;
        Status = "SUBMITTED";
        SubmittedOnUtc = DateTime.UtcNow;
    }

    public static Result<ScholarshipApplication> Submit(
        Guid studentId,
        string studentNumber,
        string studentName,
        string program,
        int yearLevel,
        string schemeId,
        string schemeName,
        string sponsor,
        string discountType,
        decimal discountValue,
        decimal gpa,
        int enrolledUnits,
        decimal tuitionFeeTotal,
        Guid? studentBillingId = null,
        string? applicationCode = null)
    {
        if (studentId == Guid.Empty)
            return Result<ScholarshipApplication>.Failure(new Error("Finance.InvalidStudentId", "A valid student ID is required."));

        if (string.IsNullOrWhiteSpace(studentName) || string.IsNullOrWhiteSpace(schemeId) || string.IsNullOrWhiteSpace(schemeName))
            return Result<ScholarshipApplication>.Failure(new Error("Finance.InvalidScholarshipApplication", "Student name, scheme ID, and scheme name are required."));

        if (tuitionFeeTotal <= 0m)
            return Result<ScholarshipApplication>.Failure(new Error("Finance.InvalidAmount", "Tuition fee total must be greater than zero."));

        if (discountValue <= 0m)
            return Result<ScholarshipApplication>.Failure(new Error("Finance.InvalidDeduction", "Discount value must be greater than zero."));

        var resolvedCode = string.IsNullOrWhiteSpace(applicationCode)
            ? $"app-{Guid.NewGuid().ToString("N")[..8]}"
            : applicationCode.Trim();

        return Result<ScholarshipApplication>.Success(new ScholarshipApplication(
            Guid.NewGuid(),
            resolvedCode,
            studentId,
            studentBillingId,
            studentNumber,
            studentName,
            program,
            yearLevel,
            schemeId,
            schemeName,
            sponsor,
            discountType,
            discountValue,
            gpa,
            enrolledUnits,
            tuitionFeeTotal));
    }

    public Result<bool> Approve(decimal approvedDiscountAmount)
    {
        if (Status == "APPROVED")
            return Result<bool>.Failure(new Error("Finance.ScholarshipAlreadyApproved", "Scholarship application has already been approved."));

        if (Status == "REJECTED")
            return Result<bool>.Failure(new Error("Finance.ScholarshipAlreadyRejected", "Rejected scholarship applications cannot be approved."));

        if (approvedDiscountAmount <= 0m)
            return Result<bool>.Failure(new Error("Finance.InvalidDeduction", "Approved discount amount must be greater than zero."));

        if (approvedDiscountAmount > TuitionFeeTotal)
            return Result<bool>.Failure(new Error("Finance.InvalidDeduction", "Approved discount exceeds tuition total."));

        AppliedDiscountAmount = approvedDiscountAmount;
        Status = "APPROVED";
        ReviewedOnUtc = DateTime.UtcNow;
        return Result<bool>.Success(true);
    }

    public Result<bool> Reject(string reason)
    {
        if (Status == "APPROVED")
            return Result<bool>.Failure(new Error("Finance.ScholarshipAlreadyApproved", "Approved scholarship applications cannot be rejected."));

        if (Status == "REJECTED")
            return Result<bool>.Failure(new Error("Finance.ScholarshipAlreadyRejected", "Scholarship application has already been rejected."));

        if (string.IsNullOrWhiteSpace(reason))
            return Result<bool>.Failure(new Error("Finance.InvalidRejectionReason", "Rejection reason is required."));

        Status = "REJECTED";
        RejectionReason = reason.Trim();
        ReviewedOnUtc = DateTime.UtcNow;
        return Result<bool>.Success(true);
    }
}
