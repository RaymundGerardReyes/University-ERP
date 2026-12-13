namespace Finance.Infrastructure.Repositories;

using Finance.Application.Abstractions;
using Finance.Domain.Aggregates;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public sealed class ScholarshipRepository : IScholarshipRepository
{
    private readonly FinanceDbContext _dbContext;

    public ScholarshipRepository(FinanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ScholarshipScheme>> GetSchemesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.ScholarshipSchemes
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScholarshipApplication>> GetApplicationsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.ScholarshipApplications
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<ScholarshipApplication?> GetApplicationByIdOrCodeAsync(string idOrCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idOrCode))
        {
            return null;
        }

        var trimmed = idOrCode.Trim();
        var lower = trimmed.ToLowerInvariant();

        if (Guid.TryParse(trimmed, out var guid))
        {
            return await _dbContext.ScholarshipApplications
                .FirstOrDefaultAsync(a => a.Id == guid || a.ApplicationCode.ToLower() == lower, cancellationToken);
        }

        return await _dbContext.ScholarshipApplications
            .FirstOrDefaultAsync(a => a.ApplicationCode.ToLower() == lower, cancellationToken);
    }

    public async Task UpdateApplicationAsync(ScholarshipApplication application, CancellationToken cancellationToken = default)
    {
        _dbContext.ScholarshipApplications.Update(application);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
