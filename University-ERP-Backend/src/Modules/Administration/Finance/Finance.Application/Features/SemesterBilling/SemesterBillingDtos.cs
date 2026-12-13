namespace Finance.Application.Features.SemesterBilling;

using System.Collections.Generic;

public sealed record AssessmentCategoryDto(string Category, decimal Amount);

public sealed record SemesterAssessmentDto(
    string AssessmentId,
    string StudentId,
    string TermId,
    decimal TotalAssessed,
    IReadOnlyList<AssessmentCategoryDto> Breakdown,
    string Status,
    string AssessedAtUtc);

public sealed record SemesterInvoiceDto(
    string InvoiceId,
    string StudentId,
    string TermId,
    decimal AmountDue,
    decimal AmountPaid,
    string DueDate,
    string Status);
