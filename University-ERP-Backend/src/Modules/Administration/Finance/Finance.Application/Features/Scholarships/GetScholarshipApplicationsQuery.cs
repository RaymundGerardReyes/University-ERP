namespace Finance.Application.Features.Scholarships;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record GetScholarshipApplicationsQuery(string? SemesterId = null) : IRequest<Result<IReadOnlyList<GrantApplicationDto>>>;

public sealed class GetScholarshipApplicationsQueryHandler : IRequestHandler<GetScholarshipApplicationsQuery, Result<IReadOnlyList<GrantApplicationDto>>>
{
    private readonly IScholarshipRepository _repository;

    public GetScholarshipApplicationsQueryHandler(IScholarshipRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<GrantApplicationDto>>> Handle(GetScholarshipApplicationsQuery request, CancellationToken cancellationToken)
    {
        var applications = await _repository.GetApplicationsAsync(cancellationToken);

        var dtos = applications
            .OrderByDescending(a => a.SubmittedOnUtc)
            .Select(a => new GrantApplicationDto(
                a.ApplicationCode,
                a.StudentId.ToString(),
                a.StudentNumber,
                a.StudentName,
                a.Program,
                a.YearLevel,
                a.SchemeId,
                a.SchemeName,
                a.Sponsor,
                a.DiscountType,
                a.DiscountValue,
                a.AppliedDiscountAmount,
                a.Gpa,
                a.EnrolledUnits,
                a.TuitionFeeTotal,
                a.Status,
                a.SubmittedOnUtc.ToString("yyyy-MM-dd")))
            .ToList()
            .AsReadOnly();

        return Result<IReadOnlyList<GrantApplicationDto>>.Success(dtos);
    }
}
