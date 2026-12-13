namespace Finance.Domain.Aggregates;

using SharedKernel.Domain.Primitives;
using System;
using System.Collections.Generic;
using System.Linq;

public sealed class DepartmentBudget : AggregateRoot<Guid>
{
    private readonly List<BudgetLineItem> _lineItems = new();

    public string BudgetCode { get; private set; } = string.Empty;
    public string DepartmentCode { get; private set; } = string.Empty;
    public string DepartmentName { get; private set; } = string.Empty;
    public string FiscalYear { get; private set; } = string.Empty;
    public decimal AllocatedAmount { get; private set; }
    public decimal SpentAmount { get; private set; }
    public decimal RemainingAmount => AllocatedAmount - SpentAmount;
    public string Status { get; private set; } = "ON_TRACK";
    public DateTime CreatedOnUtc { get; private set; }

    public IReadOnlyCollection<BudgetLineItem> LineItems => _lineItems.AsReadOnly();

    private DepartmentBudget() { }

    private DepartmentBudget(
        Guid id,
        string budgetCode,
        string departmentCode,
        string departmentName,
        string fiscalYear,
        decimal allocatedAmount) : base(id)
    {
        BudgetCode = budgetCode;
        DepartmentCode = departmentCode.Trim();
        DepartmentName = departmentName.Trim();
        FiscalYear = fiscalYear.Trim();
        AllocatedAmount = allocatedAmount;
        SpentAmount = 0m;
        CreatedOnUtc = DateTime.UtcNow;
        RecalculateStatus();
    }

    public static Result<DepartmentBudget> Create(
        string departmentCode,
        string departmentName,
        string fiscalYear,
        decimal allocatedAmount,
        string? budgetCode = null)
    {
        if (string.IsNullOrWhiteSpace(departmentCode) ||
            string.IsNullOrWhiteSpace(departmentName) ||
            string.IsNullOrWhiteSpace(fiscalYear))
        {
            return Result<DepartmentBudget>.Failure(new Error("Finance.InvalidBudgetDetails", "Department code, name, and fiscal year are required."));
        }

        if (allocatedAmount <= 0m)
        {
            return Result<DepartmentBudget>.Failure(new Error("Finance.InvalidAmount", "Allocated budget amount must be greater than zero."));
        }

        var resolvedCode = string.IsNullOrWhiteSpace(budgetCode)
            ? $"BDG-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : budgetCode.Trim();

        return Result<DepartmentBudget>.Success(new DepartmentBudget(
            Guid.NewGuid(),
            resolvedCode,
            departmentCode,
            departmentName,
            fiscalYear,
            allocatedAmount));
    }

    public Result<BudgetLineItem> AddLineItem(
        string category,
        decimal allocated,
        decimal spent = 0m,
        string? lineItemCode = null)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return Result<BudgetLineItem>.Failure(new Error("Finance.InvalidBudgetDetails", "Line item category is required."));
        }

        if (allocated < 0m || spent < 0m)
        {
            return Result<BudgetLineItem>.Failure(new Error("Finance.InvalidAmount", "Line item amounts cannot be negative."));
        }

        var resolvedItemCode = string.IsNullOrWhiteSpace(lineItemCode)
            ? $"li-{Guid.NewGuid().ToString("N")[..8]}"
            : lineItemCode.Trim();

        var item = new BudgetLineItem(Guid.NewGuid(), Id, resolvedItemCode, category.Trim(), allocated, spent);
        _lineItems.Add(item);
        return Result<BudgetLineItem>.Success(item);
    }

    public Result<bool> RecordExpenditure(decimal amount, string? category = null)
    {
        if (amount <= 0m)
        {
            return Result<bool>.Failure(new Error("Finance.InvalidAmount", "Expenditure amount must be greater than zero."));
        }

        SpentAmount += amount;

        if (!string.IsNullOrWhiteSpace(category))
        {
            var matchingItem = _lineItems.FirstOrDefault(li =>
                li.Category.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase));
            matchingItem?.AddSpend(amount);
        }

        RecalculateStatus();
        return Result<bool>.Success(true);
    }

    private void RecalculateStatus()
    {
        Status = SpentAmount > AllocatedAmount
            ? "OVER_BUDGET"
            : (SpentAmount >= AllocatedAmount * 0.85m ? "NEAR_LIMIT" : "ON_TRACK");
    }
}

public sealed class BudgetLineItem : Entity<Guid>
{
    public Guid DepartmentBudgetId { get; private set; }
    public string LineItemCode { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public decimal Allocated { get; private set; }
    public decimal Spent { get; private set; }
    public decimal Remaining => Allocated - Spent;

    private BudgetLineItem() { }

    internal BudgetLineItem(
        Guid id,
        Guid departmentBudgetId,
        string lineItemCode,
        string category,
        decimal allocated,
        decimal spent) : base(id)
    {
        DepartmentBudgetId = departmentBudgetId;
        LineItemCode = lineItemCode;
        Category = category;
        Allocated = allocated;
        Spent = spent;
    }

    internal void AddSpend(decimal amount)
    {
        Spent += amount;
    }
}
