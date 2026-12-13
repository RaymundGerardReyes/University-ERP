namespace Finance.Application.Features.Scholarships;

public sealed record ScholarshipSchemeDto(
    string Id,
    string Name,
    string Type,
    string DiscountType,
    decimal Value,
    decimal MinGpaRequired,
    string Sponsor);

public sealed record GrantApplicationDto(
    string Id,
    string StudentId,
    string StudentNumber,
    string StudentName,
    string Program,
    int YearLevel,
    string SchemeId,
    string SchemeName,
    string Sponsor,
    string DiscountType,
    decimal DiscountValue,
    decimal AppliedDiscountAmount,
    decimal Gpa,
    int EnrolledUnits,
    decimal TuitionFeeTotal,
    string Status,
    string SubmittedDate);

public sealed record ScholarshipGrantItemDto(
    string Id,
    string StudentId,
    string StudentName,
    string Program,
    string GrantName,
    string GrantType,
    decimal DiscountAmount,
    decimal DiscountPercentage,
    string VerificationStatus,
    string ApplicationStatus,
    string VerifiedBy);

public sealed record ScholarshipSummaryDto(
    decimal TotalDisbursedAid,
    int ActiveRecipients,
    int PendingVerifications);
