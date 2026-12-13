namespace Finance.Application.Features.Budgets;

using System.Collections.Generic;

public sealed record BudgetLineItemDto(
    string Id,
    string Category,
    decimal Allocated,
    decimal Spent,
    decimal Remaining);

public sealed record DepartmentBudgetDto(
    string BudgetId,
    string DepartmentCode,
    string DepartmentName,
    string FiscalYear,
    decimal AllocatedAmount,
    decimal SpentAmount,
    decimal RemainingAmount,
    string Status,
    IReadOnlyList<BudgetLineItemDto> LineItems);

public sealed record BudgetSummaryDto(
    string FiscalYear,
    decimal TotalAllocated,
    decimal TotalSpent,
    decimal TotalRemaining);
