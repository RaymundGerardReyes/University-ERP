namespace Finance.Application.Features.SemesterBilling;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record GetPendingSemesterAssessmentsQuery(string? TermId = null)
    : IRequest<Result<IReadOnlyList<SemesterAssessmentDto>>>;

public sealed class GetPendingSemesterAssessmentsQueryHandler
    : IRequestHandler<GetPendingSemesterAssessmentsQuery, Result<IReadOnlyList<SemesterAssessmentDto>>>
{
    private readonly IStudentBillingRepository _repository;

    public GetPendingSemesterAssessmentsQueryHandler(IStudentBillingRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<SemesterAssessmentDto>>> Handle(
        GetPendingSemesterAssessmentsQuery request,
        CancellationToken cancellationToken)
    {
        var billings = await _repository.GetAllAsync(cancellationToken);

        IEnumerable<Finance.Domain.Aggregates.StudentBilling> query = billings;
        if (!string.IsNullOrWhiteSpace(request.TermId))
        {
            var requestedTerm = request.TermId.Trim();
            query = query.Where(b => string.Equals(
                string.IsNullOrWhiteSpace(b.TermId) ? "TERM-FALL-2026" : b.TermId,
                requestedTerm,
                StringComparison.OrdinalIgnoreCase));
        }

        var dtos = query
            .OrderByDescending(b => b.IssuedOnUtc)
            .Select(b =>
            {
                var termId = string.IsNullOrWhiteSpace(b.TermId) ? "TERM-FALL-2026" : b.TermId;
                var status = (b.IsFinalized || b.Status is "Cleared" or "FullyPaid" or "PAID" or "Paid")
                    ? "FINALIZED"
                    : "DRAFT";

                return new SemesterAssessmentDto(
                    AssessmentId: $"ASS-{b.Id.ToString()[..8]}",
                    StudentId: b.StudentId.ToString(),
                    TermId: termId,
                    TotalAssessed: b.TotalAmount,
                    Breakdown: new List<AssessmentCategoryDto>
                    {
                        new("Base Tuition Fee", Math.Round(b.TotalAmount * 0.80m, 2)),
                        new("Laboratory & Learning Resources", Math.Round(b.TotalAmount * 0.15m, 2)),
                        new("Registration & Matriculation", Math.Round(b.TotalAmount * 0.05m, 2))
                    },
                    Status: status,
                    AssessedAtUtc: b.IssuedOnUtc.ToString("o"));
            })
            .ToList()
            .AsReadOnly();

        return Result<IReadOnlyList<SemesterAssessmentDto>>.Success(dtos);
    }
}
