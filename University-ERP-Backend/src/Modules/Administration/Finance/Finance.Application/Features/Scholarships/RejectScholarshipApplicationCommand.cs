namespace Finance.Application.Features.Scholarships;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System.Threading;
using System.Threading.Tasks;

public sealed record RejectScholarshipApplicationCommand(
    string ApplicationId,
    string Reason) : IRequest<Result<GrantApplicationDto>>;

public sealed class RejectScholarshipApplicationCommandHandler : IRequestHandler<RejectScholarshipApplicationCommand, Result<GrantApplicationDto>>
{
    private readonly IScholarshipRepository _scholarshipRepository;

    public RejectScholarshipApplicationCommandHandler(IScholarshipRepository scholarshipRepository)
    {
        _scholarshipRepository = scholarshipRepository;
    }

    public async Task<Result<GrantApplicationDto>> Handle(RejectScholarshipApplicationCommand request, CancellationToken cancellationToken)
    {
        var application = await _scholarshipRepository.GetApplicationByIdOrCodeAsync(request.ApplicationId, cancellationToken);
        if (application is null)
        {
            return Result<GrantApplicationDto>.Failure(new Error(
                "Finance.ScholarshipNotFound",
                $"Scholarship application '{request.ApplicationId}' was not found."));
        }

        var rejectResult = application.Reject(request.Reason);
        if (rejectResult.IsFailure)
        {
            return Result<GrantApplicationDto>.Failure(rejectResult.Error);
        }

        await _scholarshipRepository.UpdateApplicationAsync(application, cancellationToken);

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
