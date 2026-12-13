namespace Inventory.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Inventory.Application.Abstractions;
using Inventory.Domain.Aggregates;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public sealed class StockItemRepository : IStockItemRepository
{
    private readonly InventoryDbContext _dbContext;

    public StockItemRepository(InventoryDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StockItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<StockItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockItems
            .AsNoTracking()
            .OrderBy(i => i.ItemName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(StockItem item, CancellationToken cancellationToken = default)
    {
        await _dbContext.StockItems.AddAsync(item, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(StockItem item, CancellationToken cancellationToken = default)
    {
        _dbContext.StockItems.Update(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
