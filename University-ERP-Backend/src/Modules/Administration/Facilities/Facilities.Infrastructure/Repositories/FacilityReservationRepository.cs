namespace Facilities.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Facilities.Application.Abstractions;
using Facilities.Domain.Aggregates;
using Facilities.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public sealed class FacilityReservationRepository : IFacilityReservationRepository
{
    private readonly FacilitiesDbContext _dbContext;

    public FacilityReservationRepository(FacilitiesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> HasConflictAsync(
        string roomName,
        DateTime startTime,
        DateTime endTime,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.FacilityReservations
            .AsNoTracking()
            .AnyAsync(
                r => r.RoomName == roomName
                     && r.Status == "Confirmed"
                     && r.StartTime < endTime
                     && r.EndTime > startTime,
                cancellationToken);
    }

    public async Task AddAsync(FacilityReservation reservation, CancellationToken cancellationToken = default)
    {
        await _dbContext.FacilityReservations.AddAsync(reservation, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FacilityReservation>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.FacilityReservations
            .AsNoTracking()
            .OrderByDescending(r => r.StartTime)
            .ToListAsync(cancellationToken);
    }
}
