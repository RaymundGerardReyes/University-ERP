namespace Transport.Application.Abstractions;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Transport.Domain.Aggregates;

public interface IBusRouteRepository
{
    Task<BusRoute?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusRoute>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(BusRoute route, CancellationToken cancellationToken = default);
    Task UpdateAsync(BusRoute route, CancellationToken cancellationToken = default);
}
