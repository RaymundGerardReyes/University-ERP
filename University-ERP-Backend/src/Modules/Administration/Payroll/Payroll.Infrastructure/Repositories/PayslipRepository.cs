namespace Payroll.Infrastructure.Repositories;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Abstractions;
using Payroll.Domain.Aggregates;
using Payroll.Infrastructure.Persistence;

public sealed class PayslipRepository : IPayslipRepository
{
    private readonly PayrollDbContext _dbContext;

    public PayslipRepository(PayrollDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Payslip payslip, CancellationToken cancellationToken = default)
    {
        await _dbContext.Payslips.AddAsync(payslip, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Payslip>> GetAllAsync(string? payPeriod = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Payslips.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(payPeriod))
        {
            var normalized = payPeriod.Trim();
            query = query.Where(p => p.PayPeriod == normalized);
        }

        return await query
            .OrderByDescending(p => p.IssuedOnUtc)
            .ToListAsync(cancellationToken);
    }
}
