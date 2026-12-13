namespace Finance.Application.Features.GetInvoices;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed class GetInvoicesQueryHandler : IRequestHandler<GetInvoicesQuery, Result<IReadOnlyList<InvoiceDto>>>
{
    private readonly IStudentBillingRepository _repository;

    public GetInvoicesQueryHandler(IStudentBillingRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<InvoiceDto>>> Handle(GetInvoicesQuery request, CancellationToken cancellationToken)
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
                var normalizedStatus =
                    (b.PaidAmount >= b.TotalAmount && b.TotalAmount >= 0m) ||
                    b.Status is "PAID" or "FullyPaid" or "Paid" or "Cleared"
                        ? "PAID"
                        : (b.PaidAmount > 0m || b.Status is "PARTIAL" or "PartiallyPaid"
                            ? "PARTIAL"
                            : "UNPAID");

                var dueDate = (b.DueDateUtc == default ? b.IssuedOnUtc.AddDays(30) : b.DueDateUtc)
                    .ToString("yyyy-MM-dd");

                return new InvoiceDto(
                    b.Id.ToString(),
                    b.StudentId.ToString(),
                    string.IsNullOrWhiteSpace(b.TermId) ? "TERM-FALL-2026" : b.TermId,
                    b.TotalAmount,
                    b.PaidAmount,
                    dueDate,
                    normalizedStatus,
                    b.Description,
                    b.IssuedOnUtc);
            })
            .ToList()
            .AsReadOnly();

        return Result<IReadOnlyList<InvoiceDto>>.Success(dtos);
    }
}
