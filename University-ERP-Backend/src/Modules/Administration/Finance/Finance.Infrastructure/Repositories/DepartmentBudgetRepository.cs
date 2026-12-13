namespace Finance.Infrastructure.Repositories;

using Finance.Application.Abstractions;
using Finance.Domain.Aggregates;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed class DepartmentBudgetRepository : IDepartmentBudgetRepository
{
    private readonly FinanceDbContext _dbContext;

    public DepartmentBudgetRepository(FinanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<DepartmentBudget>> GetByFiscalYearAsync(string fiscalYear, CancellationToken cancellationToken = default)
    {
        var normalizedYear = fiscalYear.Trim().ToLowerInvariant();
        return await _dbContext.DepartmentBudgets
            .AsNoTracking()
            .Include(b => b.LineItems)
            .Where(b => b.FiscalYear.ToLower() == normalizedYear)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsByDepartmentAndYearAsync(string departmentCode, string fiscalYear, CancellationToken cancellationToken = default)
    {
        var normalizedDept = departmentCode.Trim().ToLowerInvariant();
        var normalizedYear = fiscalYear.Trim().ToLowerInvariant();
        return await _dbContext.DepartmentBudgets
            .AnyAsync(b => b.DepartmentCode.ToLower() == normalizedDept && b.FiscalYear.ToLower() == normalizedYear, cancellationToken);
    }

    public async Task<int> GetCountAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.DepartmentBudgets.CountAsync(cancellationToken);
    }

    public async Task AddAsync(DepartmentBudget budget, CancellationToken cancellationToken = default)
    {
        await _dbContext.DepartmentBudgets.AddAsync(budget, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(DepartmentBudget budget, CancellationToken cancellationToken = default)
    {
        _dbContext.DepartmentBudgets.Update(budget);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
