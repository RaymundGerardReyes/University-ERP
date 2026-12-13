namespace HumanResources.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HumanResources.Application.Abstractions;
using HumanResources.Domain.Aggregates;
using HumanResources.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public sealed class EmployeeRepository : IEmployeeRepository
{
    private readonly HumanResourcesDbContext _dbContext;

    public EmployeeRepository(HumanResourcesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        await _dbContext.Employees.AddAsync(employee, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .AsNoTracking()
            .OrderByDescending(e => e.HiredOnUtc)
            .ToListAsync(cancellationToken);
    }
}
