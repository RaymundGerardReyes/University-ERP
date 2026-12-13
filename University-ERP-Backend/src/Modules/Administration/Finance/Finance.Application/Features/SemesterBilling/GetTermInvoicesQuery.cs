namespace Finance.Application.Features.SemesterBilling;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record GetTermInvoicesQuery(string? TermId = null) : IRequest<Result<IReadOnlyList<SemesterInvoiceDto>>>;

public sealed class GetTermInvoicesQueryHandler
    : IRequestHandler<GetTermInvoicesQuery, Result<IReadOnlyList<SemesterInvoiceDto>>>
{
    private readonly IStudentBillingRepository _repository;

    public GetTermInvoicesQueryHandler(IStudentBillingRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<SemesterInvoiceDto>>> Handle(
        GetTermInvoicesQuery request,
        CancellationToken cancellationToken)
    {
        var billings = await _repository.GetAllAsync(cancellationToken);

        IEnumerable<Finance.Domain.Aggregates.StudentBilling> query = billings
            .Where(b => b.IsFinalized ||
                        b.Status is "Cleared" or "FullyPaid" or "PAID" or "Paid" or "PARTIAL" or "PartiallyPaid");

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
                var dueDate = (b.DueDateUtc == default ? b.IssuedOnUtc.AddDays(30) : b.DueDateUtc)
                    .ToString("yyyy-MM-dd");

                var normalizedStatus =
                    (b.PaidAmount >= b.TotalAmount && b.TotalAmount >= 0m) ||
                    b.Status is "PAID" or "FullyPaid" or "Paid" or "Cleared"
                        ? "PAID"
                        : (b.PaidAmount > 0m || b.Status is "PARTIAL" or "PartiallyPaid"
                            ? "PARTIAL"
                            : "UNPAID");

                return new SemesterInvoiceDto(
                    InvoiceId: $"INV-{b.Id.ToString()[..8]}",
                    StudentId: b.StudentId.ToString(),
                    TermId: string.IsNullOrWhiteSpace(b.TermId) ? "TERM-FALL-2026" : b.TermId,
                    AmountDue: b.TotalAmount,
                    AmountPaid: b.PaidAmount,
                    DueDate: dueDate,
                    Status: normalizedStatus);
            })
            .ToList()
            .AsReadOnly();

        return Result<IReadOnlyList<SemesterInvoiceDto>>.Success(dtos);
    }
}
