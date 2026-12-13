namespace Facilities.Infrastructure.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Contracts.PublicApiContracts.Governance;
using Facilities.Application.Abstractions;

public sealed class FacilitiesSpaceAvailabilityApiAdapter : IFacilitiesSpaceAvailabilityApi
{
    private static readonly IReadOnlyList<RoomAvailabilityDto> CampusRoomCatalog =
    [
        new RoomAvailabilityDto("Room 101", 40, "Main Academic Building"),
        new RoomAvailabilityDto("Room 102", 40, "Main Academic Building"),
        new RoomAvailabilityDto("Lab 201", 35, "College of Computer Studies"),
        new RoomAvailabilityDto("Auditorium A", 250, "University Hall")
    ];

    private readonly IFacilityReservationRepository _repository;

    public FacilitiesSpaceAvailabilityApiAdapter(IFacilityReservationRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> IsRoomAvailableAsync(
        string roomName,
        DateTime startTime,
        DateTime endTime,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(roomName) || startTime >= endTime)
        {
            return false;
        }

        return !await _repository.HasConflictAsync(roomName.Trim(), startTime, endTime, cancellationToken);
    }

    public async Task<IReadOnlyCollection<RoomAvailabilityDto>> GetAvailableRoomsAsync(
        int minimumCapacity,
        DateTime startTime,
        DateTime endTime,
        CancellationToken cancellationToken = default)
    {
        if (startTime >= endTime)
        {
            return Array.Empty<RoomAvailabilityDto>();
        }

        var reservations = await _repository.GetAllAsync(cancellationToken);
        var bookedRooms = reservations
            .Where(r => r.Status == "Confirmed" && r.StartTime < endTime && r.EndTime > startTime)
            .Select(r => r.RoomName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return CampusRoomCatalog
            .Where(room => room.Capacity >= minimumCapacity && !bookedRooms.Contains(room.RoomName))
            .ToList();
    }
}
