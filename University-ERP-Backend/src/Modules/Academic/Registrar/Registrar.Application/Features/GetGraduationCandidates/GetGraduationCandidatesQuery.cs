namespace Registrar.Application.Features.GetGraduationCandidates;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Registrar.Application.Abstractions;

public sealed record GraduationCandidateItemDto(
    string Id,
    string Name,
    string Program,
    decimal Gpa,
    string Status,
    string LatinHonors
);

public sealed record GetGraduationCandidatesQuery() : IRequest<IReadOnlyList<GraduationCandidateItemDto>>;

public sealed class GetGraduationCandidatesQueryHandler : IRequestHandler<GetGraduationCandidatesQuery, IReadOnlyList<GraduationCandidateItemDto>>
{
    private readonly IRegistrarRepository _repository;

    public GetGraduationCandidatesQueryHandler(IRegistrarRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<GraduationCandidateItemDto>> Handle(GetGraduationCandidatesQuery request, CancellationToken cancellationToken)
    {
        var items = await _repository.GetAllGraduationClearancesAsync(cancellationToken);
        return items
            .Select(c => new GraduationCandidateItemDto(
                Id: c.Id.ToString(),
                Name: c.StudentId.ToString(),
                Program: c.DegreeProgram,
                Gpa: c.CumulativeGPA,
                Status: c.ClearanceStatus,
                LatinHonors: c.LatinHonors))
            .ToList();
    }
}
