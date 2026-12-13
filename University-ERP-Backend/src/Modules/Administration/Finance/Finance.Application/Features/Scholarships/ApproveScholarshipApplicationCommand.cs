namespace Finance.Application.Features.Scholarships;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record ApproveScholarshipApplicationCommand(
    string ApplicationId,
    decimal ApprovedDiscountAmount) : IRequest<Result<GrantApplicationDto>>;

public sealed class ApproveScholarshipApplicationCommandHandler : IRequestHandler<ApproveScholarshipApplicationCommand, Result<GrantApplicationDto>>
{
    private readonly IScholarshipRepository _scholarshipRepository;
    private readonly IStudentBillingRepository _billingRepository;

    public ApproveScholarshipApplicationCommandHandler(
        IScholarshipRepository scholarshipRepository,
        IStudentBillingRepository billingRepository)
    {
        _scholarshipRepository = scholarshipRepository;
        _billingRepository = billingRepository;
    }

    public async Task<Result<GrantApplicationDto>> Handle(ApproveScholarshipApplicationCommand request, CancellationToken cancellationToken)
    {
        var application = await _scholarshipRepository.GetApplicationByIdOrCodeAsync(request.ApplicationId, cancellationToken);
        if (application is null)
        {
            return Result<GrantApplicationDto>.Failure(new Error(
                "Finance.ScholarshipNotFound",
                $"Scholarship application '{request.ApplicationId}' was not found."));
        }

        // Validate application invariants first before touching billing
        if (application.Status == "APPROVED")
        {
            return Result<GrantApplicationDto>.Failure(new Error(
                "Finance.ScholarshipAlreadyApproved",
                "Scholarship application has already been approved."));
        }

        if (application.Status == "REJECTED")
        {
            return Result<GrantApplicationDto>.Failure(new Error(
                "Finance.ScholarshipAlreadyRejected",
                "Rejected scholarship applications cannot be approved."));
        }

        if (request.ApprovedDiscountAmount <= 0m)
        {
            return Result<GrantApplicationDto>.Failure(new Error(
                "Finance.InvalidDeduction",
                "Approved discount amount must be greater than zero."));
        }

        if (request.ApprovedDiscountAmount > application.TuitionFeeTotal)
        {
            return Result<GrantApplicationDto>.Failure(new Error(
                "Finance.InvalidDeduction",
                "Approved discount exceeds tuition total."));
        }

        // Resolve target StudentBilling deterministically
        Finance.Domain.Aggregates.StudentBilling? billing = null;
        if (application.StudentBillingId.HasValue)
        {
            billing = await _billingRepository.GetByIdAsync(application.StudentBillingId.Value, cancellationToken);
        }
        else
        {
            var allBillings = await _billingRepository.GetAllAsync(cancellationToken);
            billing = allBillings
                .Where(b => b.StudentId == application.StudentId &&
                            !string.Equals(b.Status, "Cleared", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(b.Status, "Paid", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(b.Status, "FullyPaid", StringComparison.OrdinalIgnoreCase) &&
                            (b.TotalAmount - b.PaidAmount) > 0m)
                .OrderByDescending(b => b.TotalAmount - b.PaidAmount)
                .FirstOrDefault();
        }

        if (billing is not null)
        {
            var applyResult = billing.ApplyScholarship(request.ApprovedDiscountAmount, application.SchemeName);
            if (applyResult.IsFailure)
            {
                return Result<GrantApplicationDto>.Failure(applyResult.Error);
            }
        }

        var approveResult = application.Approve(request.ApprovedDiscountAmount);
        if (approveResult.IsFailure)
        {
            return Result<GrantApplicationDto>.Failure(approveResult.Error);
        }

        await _scholarshipRepository.SaveChangesAsync(cancellationToken);

        return Result<GrantApplicationDto>.Success(new GrantApplicationDto(
            application.ApplicationCode,
            application.StudentId.ToString(),
            application.StudentNumber,
            application.StudentName,
            application.Program,
            application.YearLevel,
            application.SchemeId,
            application.SchemeName,
            application.Sponsor,
            application.DiscountType,
            application.DiscountValue,
            application.AppliedDiscountAmount,
            application.Gpa,
            application.EnrolledUnits,
            application.TuitionFeeTotal,
            application.Status,
            application.SubmittedOnUtc.ToString("yyyy-MM-dd")));
    }
}
