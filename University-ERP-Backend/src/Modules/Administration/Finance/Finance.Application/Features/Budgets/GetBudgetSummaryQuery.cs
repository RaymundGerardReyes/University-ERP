namespace Finance.Application.Features.Budgets;

using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record GetBudgetSummaryQuery(string? FiscalYear = null) : IRequest<Result<BudgetSummaryDto>>;

public sealed class GetBudgetSummaryQueryHandler : IRequestHandler<GetBudgetSummaryQuery, Result<BudgetSummaryDto>>
{
    private readonly IDepartmentBudgetRepository _repository;

    public GetBudgetSummaryQueryHandler(IDepartmentBudgetRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<BudgetSummaryDto>> Handle(GetBudgetSummaryQuery request, CancellationToken cancellationToken)
    {
        var year = string.IsNullOrWhiteSpace(request.FiscalYear) ? "FY2026-2027" : request.FiscalYear.Trim();
        var budgets = await _repository.GetByFiscalYearAsync(year, cancellationToken);

        decimal totalAllocated = budgets.Sum(b => b.AllocatedAmount);
        decimal totalSpent = budgets.Sum(b => b.SpentAmount);

        return Result<BudgetSummaryDto>.Success(new BudgetSummaryDto(
            year,
            totalAllocated,
            totalSpent,
            totalAllocated - totalSpent));
    }
}
