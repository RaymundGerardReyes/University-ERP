namespace Finance.Application.Abstractions;

using Finance.Domain.Aggregates;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public interface IDepartmentBudgetRepository
{
    Task<IReadOnlyList<DepartmentBudget>> GetByFiscalYearAsync(string fiscalYear, CancellationToken cancellationToken = default);
    Task<bool> ExistsByDepartmentAndYearAsync(string departmentCode, string fiscalYear, CancellationToken cancellationToken = default);
    Task<int> GetCountAsync(CancellationToken cancellationToken = default);
    Task AddAsync(DepartmentBudget budget, CancellationToken cancellationToken = default);
    Task UpdateAsync(DepartmentBudget budget, CancellationToken cancellationToken = default);
}
