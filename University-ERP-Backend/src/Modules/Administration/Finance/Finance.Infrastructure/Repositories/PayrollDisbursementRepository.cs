namespace Finance.Infrastructure.Repositories;

using Finance.Application.Abstractions;
using Finance.Domain.Aggregates;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed class PayrollDisbursementRepository : IPayrollDisbursementRepository
{
    private readonly FinanceDbContext _dbContext;

    public PayrollDisbursementRepository(FinanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PayrollDisbursement?> GetByPayrollBatchIdAsync(Guid payrollBatchId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.PayrollDisbursements
            .FirstOrDefaultAsync(p => p.PayrollBatchId == payrollBatchId, cancellationToken);
    }

    public async Task<IReadOnlyList<PayrollDisbursement>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.PayrollDisbursements
            .AsNoTracking()
            .OrderByDescending(p => p.RecordedOnUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(PayrollDisbursement disbursement, CancellationToken cancellationToken = default)
    {
        await _dbContext.PayrollDisbursements.AddAsync(disbursement, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(PayrollDisbursement disbursement, CancellationToken cancellationToken = default)
    {
        _dbContext.PayrollDisbursements.Update(disbursement);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
