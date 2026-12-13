namespace Finance.Application.Features.Scholarships;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record GetScholarshipSummaryQuery() : IRequest<Result<ScholarshipSummaryDto>>;

public sealed class GetScholarshipSummaryQueryHandler : IRequestHandler<GetScholarshipSummaryQuery, Result<ScholarshipSummaryDto>>
{
    private readonly IScholarshipRepository _repository;

    public GetScholarshipSummaryQueryHandler(IScholarshipRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<ScholarshipSummaryDto>> Handle(GetScholarshipSummaryQuery request, CancellationToken cancellationToken)
    {
        var applications = await _repository.GetApplicationsAsync(cancellationToken);

        var approved = applications.Where(a => a.Status == "APPROVED").ToList();
        decimal totalDisbursed = approved.Sum(a => a.AppliedDiscountAmount);
        int activeRecipients = approved.Count;
        int pendingVerifications = applications.Count(a => a.Status is "SUBMITTED" or "UNDER_REVIEW");

        return Result<ScholarshipSummaryDto>.Success(new ScholarshipSummaryDto(
            totalDisbursed,
            activeRecipients,
            pendingVerifications));
    }
}
