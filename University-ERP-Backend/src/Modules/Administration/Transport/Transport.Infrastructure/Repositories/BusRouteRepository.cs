namespace Transport.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Transport.Application.Abstractions;
using Transport.Domain.Aggregates;
using Transport.Infrastructure.Persistence;

public sealed class BusRouteRepository : IBusRouteRepository
{
    private readonly TransportDbContext _dbContext;

    public BusRouteRepository(TransportDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<BusRoute?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.BusRoutes.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<BusRoute>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.BusRoutes
            .AsNoTracking()
            .OrderBy(r => r.RouteName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(BusRoute route, CancellationToken cancellationToken = default)
    {
        await _dbContext.BusRoutes.AddAsync(route, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(BusRoute route, CancellationToken cancellationToken = default)
    {
        _dbContext.BusRoutes.Update(route);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
