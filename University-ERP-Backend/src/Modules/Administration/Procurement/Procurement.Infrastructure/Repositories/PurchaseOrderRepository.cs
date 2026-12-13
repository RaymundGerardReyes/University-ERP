namespace Procurement.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Procurement.Application.Abstractions;
using Procurement.Domain.Aggregates;
using Procurement.Infrastructure.Persistence;

public sealed class PurchaseOrderRepository : IPurchaseOrderRepository
{
    private readonly ProcurementDbContext _dbContext;

    public PurchaseOrderRepository(ProcurementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(PurchaseOrder order, CancellationToken cancellationToken = default)
    {
        await _dbContext.PurchaseOrders.AddAsync(order, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PurchaseOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.PurchaseOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<PurchaseOrder>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.PurchaseOrders
            .AsNoTracking()
            .OrderByDescending(o => o.RequestedOnUtc)
            .ToListAsync(cancellationToken);
    }
}
