namespace AssetManagement.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssetManagement.Application.Abstractions;
using AssetManagement.Domain.Aggregates;
using AssetManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public sealed class AssetRepository : IAssetRepository
{
    private readonly AssetManagementDbContext _dbContext;

    public AssetRepository(AssetManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        await _dbContext.Assets.AddAsync(asset, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assets
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Asset>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assets
            .AsNoTracking()
            .OrderByDescending(a => a.AcquiredOnUtc)
            .ToListAsync(cancellationToken);
    }
}
