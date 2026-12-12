using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using global::Registrar.Application.Abstractions;

namespace Academic.Application.Features.Registrar.GetPendingClearances
{
    public sealed record PendingClearanceDto(
        string StudentId,
        string FullName,
        string Program,
        string ClearanceType,
        string Status,
        string RequestDate
    );

    public sealed record GetPendingClearancesQuery() : IRequest<IReadOnlyList<PendingClearanceDto>>;

    public sealed class GetPendingClearancesQueryHandler : IRequestHandler<GetPendingClearancesQuery, IReadOnlyList<PendingClearanceDto>>
    {
        private readonly IRegistrarRepository? _repository;

        public GetPendingClearancesQueryHandler(IRegistrarRepository? repository = null)
        {
            _repository = repository;
        }

        public async Task<IReadOnlyList<PendingClearanceDto>> Handle(GetPendingClearancesQuery request, CancellationToken cancellationToken)
        {
            if (_repository is null)
            {
                return Array.Empty<PendingClearanceDto>();
            }

            var pending = await _repository.GetPendingGraduationClearancesAsync(cancellationToken);

            return pending
                .Select(c => new PendingClearanceDto(
                    StudentId: c.StudentId.ToString(),
                    FullName: $"Student {c.StudentId.ToString()[..8]}",
                    Program: c.DegreeProgram,
                    ClearanceType: "Graduation",
                    Status: c.ClearanceStatus,
                    RequestDate: DateTime.UtcNow.ToString("yyyy-MM-dd")))
                .ToList();
        }
    }
}
