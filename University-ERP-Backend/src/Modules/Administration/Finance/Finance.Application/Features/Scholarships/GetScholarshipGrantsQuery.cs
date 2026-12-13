namespace Finance.Application.Features.Scholarships;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record GetScholarshipGrantsQuery() : IRequest<Result<IReadOnlyList<ScholarshipGrantItemDto>>>;

public sealed class GetScholarshipGrantsQueryHandler : IRequestHandler<GetScholarshipGrantsQuery, Result<IReadOnlyList<ScholarshipGrantItemDto>>>
{
    private readonly IScholarshipRepository _repository;

    public GetScholarshipGrantsQueryHandler(IScholarshipRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<ScholarshipGrantItemDto>>> Handle(GetScholarshipGrantsQuery request, CancellationToken cancellationToken)
    {
        var applications = await _repository.GetApplicationsAsync(cancellationToken);

        var dtos = applications
            .Where(a => a.Status == "APPROVED")
            .OrderByDescending(a => a.ReviewedOnUtc ?? a.SubmittedOnUtc)
            .Select(a =>
            {
                var pct = a.TuitionFeeTotal > 0m
                    ? Math.Round((a.AppliedDiscountAmount / a.TuitionFeeTotal) * 100m, 2)
                    : 0m;

                return new ScholarshipGrantItemDto(
                    a.ApplicationCode,
                    a.StudentId.ToString(),
                    a.StudentName,
                    a.Program,
                    a.SchemeName,
                    a.DiscountType,
                    a.AppliedDiscountAmount,
                    pct,
                    "VERIFIED",
                    "APPLIED",
                    "Office of the University Registrar");
            })
            .ToList()
            .AsReadOnly();

        return Result<IReadOnlyList<ScholarshipGrantItemDto>>.Success(dtos);
    }
}
