using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using global::Registrar.Application.Abstractions;

namespace Academic.Application.Features.Registrar.GetValidationQueue
{
    public sealed record ValidationQueueItemDto(
        string StudentId,
        string FullName,
        string Program,
        int EnrolledCredits,
        string Status,
        string SubmittedDate
    );

    public sealed record GetEnrollmentValidationQueueQuery() : IRequest<IReadOnlyList<ValidationQueueItemDto>>;

    public sealed class GetEnrollmentValidationQueueQueryHandler : IRequestHandler<GetEnrollmentValidationQueueQuery, IReadOnlyList<ValidationQueueItemDto>>
    {
        private readonly IRegistrarRepository? _repository;

        public GetEnrollmentValidationQueueQueryHandler(IRegistrarRepository? repository = null)
        {
            _repository = repository;
        }

        public async Task<IReadOnlyList<ValidationQueueItemDto>> Handle(GetEnrollmentValidationQueueQuery request, CancellationToken cancellationToken)
        {
            if (_repository is null)
            {
                return Array.Empty<ValidationQueueItemDto>();
            }

            var pending = await _repository.GetPendingValidationQueueAsync(cancellationToken);

            return pending
                .GroupBy(r => new { r.StudentId, r.AcademicTerm })
                .Select(g => new ValidationQueueItemDto(
                    StudentId: g.Key.StudentId.ToString(),
                    FullName: $"Student {g.Key.StudentId.ToString()[..8]}",
                    Program: g.Key.AcademicTerm,
                    EnrolledCredits: g.Count() * 3,
                    Status: "PendingValidation",
                    SubmittedDate: g.Max(x => x.RegisteredOnUtc).ToString("yyyy-MM-dd")))
                .ToList();
        }
    }
}
