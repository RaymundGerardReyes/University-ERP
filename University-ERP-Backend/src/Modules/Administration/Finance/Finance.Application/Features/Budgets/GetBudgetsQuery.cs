namespace Finance.Application.Features.Budgets;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record GetBudgetsQuery(string? FiscalYear = null) : IRequest<Result<IReadOnlyList<DepartmentBudgetDto>>>;

public sealed class GetBudgetsQueryHandler : IRequestHandler<GetBudgetsQuery, Result<IReadOnlyList<DepartmentBudgetDto>>>
{
    private readonly IDepartmentBudgetRepository _repository;

    public GetBudgetsQueryHandler(IDepartmentBudgetRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<DepartmentBudgetDto>>> Handle(GetBudgetsQuery request, CancellationToken cancellationToken)
    {
        var year = string.IsNullOrWhiteSpace(request.FiscalYear) ? "FY2026-2027" : request.FiscalYear.Trim();
        var budgets = await _repository.GetByFiscalYearAsync(year, cancellationToken);

        var dtos = budgets
            .OrderBy(b => b.BudgetCode)
            .Select(b => new DepartmentBudgetDto(
                b.BudgetCode,
                b.DepartmentCode,
                b.DepartmentName,
                b.FiscalYear,
                b.AllocatedAmount,
                b.SpentAmount,
                b.RemainingAmount,
                b.Status,
                b.LineItems
                    .OrderBy(li => li.LineItemCode)
                    .Select(li => new BudgetLineItemDto(
                        li.LineItemCode,
                        li.Category,
                        li.Allocated,
                        li.Spent,
                        li.Remaining))
                    .ToList()))
            .ToList()
            .AsReadOnly();

        return Result<IReadOnlyList<DepartmentBudgetDto>>.Success(dtos);
    }
}
