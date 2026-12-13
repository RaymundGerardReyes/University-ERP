namespace Library.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Library.Application.Abstractions;
using Library.Domain.Aggregates;
using Library.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public sealed class CatalogItemRepository : ICatalogItemRepository
{
    private readonly LibraryDbContext _dbContext;

    public CatalogItemRepository(LibraryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CatalogItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.CatalogItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<CatalogItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.CatalogItems
            .AsNoTracking()
            .OrderBy(i => i.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(CatalogItem item, CancellationToken cancellationToken = default)
    {
        await _dbContext.CatalogItems.AddAsync(item, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(CatalogItem item, CancellationToken cancellationToken = default)
    {
        _dbContext.CatalogItems.Update(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
