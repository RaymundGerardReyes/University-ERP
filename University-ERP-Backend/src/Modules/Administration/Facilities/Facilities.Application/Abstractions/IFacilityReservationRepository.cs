namespace Facilities.Application.Abstractions;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Facilities.Domain.Aggregates;

public interface IFacilityReservationRepository
{
    Task<bool> HasConflictAsync(string roomName, DateTime startTime, DateTime endTime, CancellationToken cancellationToken = default);
    Task AddAsync(FacilityReservation reservation, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FacilityReservation>> GetAllAsync(CancellationToken cancellationToken = default);
}
