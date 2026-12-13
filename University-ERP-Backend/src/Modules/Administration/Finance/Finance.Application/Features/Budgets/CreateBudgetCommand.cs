namespace Finance.Application.Features.Budgets;

using Finance.Application.Abstractions;
using Finance.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record CreateBudgetCommand(
    string DepartmentCode,
    string DepartmentName,
    string? FiscalYear,
    decimal AllocatedAmount) : IRequest<Result<DepartmentBudgetDto>>;

public sealed class CreateBudgetCommandHandler : IRequestHandler<CreateBudgetCommand, Result<DepartmentBudgetDto>>
{
    private readonly IDepartmentBudgetRepository _repository;

    public CreateBudgetCommandHandler(IDepartmentBudgetRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<DepartmentBudgetDto>> Handle(CreateBudgetCommand request, CancellationToken cancellationToken)
    {
        var fiscalYear = string.IsNullOrWhiteSpace(request.FiscalYear) ? "FY2026-2027" : request.FiscalYear.Trim();
        var departmentCode = request.DepartmentCode?.Trim() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(departmentCode) &&
            await _repository.ExistsByDepartmentAndYearAsync(departmentCode, fiscalYear, cancellationToken))
        {
            return Result<DepartmentBudgetDto>.Failure(new Error(
                "Finance.DuplicateBudget",
                $"A budget for department '{departmentCode}' in fiscal year '{fiscalYear}' already exists."));
        }

        var budgetCode = $"BDG-{System.Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var budgetResult = DepartmentBudget.Create(
            departmentCode,
            request.DepartmentName,
            fiscalYear,
            request.AllocatedAmount,
            budgetCode);

        if (budgetResult.IsFailure)
        {
            return Result<DepartmentBudgetDto>.Failure(budgetResult.Error);
        }

        var budget = budgetResult.Value;
        await _repository.AddAsync(budget, cancellationToken);

        var dto = new DepartmentBudgetDto(
            budget.BudgetCode,
            budget.DepartmentCode,
            budget.DepartmentName,
            budget.FiscalYear,
            budget.AllocatedAmount,
            budget.SpentAmount,
            budget.RemainingAmount,
            budget.Status,
            budget.LineItems
                .Select(li => new BudgetLineItemDto(li.LineItemCode, li.Category, li.Allocated, li.Spent, li.Remaining))
                .ToList());

        return Result<DepartmentBudgetDto>.Success(dto);
    }
}
