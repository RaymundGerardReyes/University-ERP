namespace Finance.Application.Features.Scholarships;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record GetScholarshipSchemesQuery() : IRequest<Result<IReadOnlyList<ScholarshipSchemeDto>>>;

public sealed class GetScholarshipSchemesQueryHandler : IRequestHandler<GetScholarshipSchemesQuery, Result<IReadOnlyList<ScholarshipSchemeDto>>>
{
    private readonly IScholarshipRepository _repository;

    public GetScholarshipSchemesQueryHandler(IScholarshipRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<ScholarshipSchemeDto>>> Handle(GetScholarshipSchemesQuery request, CancellationToken cancellationToken)
    {
        var schemes = await _repository.GetSchemesAsync(cancellationToken);

        var dtos = schemes
            .Where(s => s.IsActive)
            .OrderBy(s => s.SchemeCode)
            .Select(s => new ScholarshipSchemeDto(
                s.SchemeCode,
                s.Name,
                s.Type,
                s.DiscountType,
                s.Value,
                s.MinGpaRequired,
                s.Sponsor))
            .ToList()
            .AsReadOnly();

        return Result<IReadOnlyList<ScholarshipSchemeDto>>.Success(dtos);
    }
}
