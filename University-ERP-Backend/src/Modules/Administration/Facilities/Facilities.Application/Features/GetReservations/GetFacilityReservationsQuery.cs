namespace Facilities.Application.Features.GetReservations;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Facilities.Application.Abstractions;
using MediatR;

public sealed record FacilityReservationDto(
    Guid Id,
    string RoomName,
    string ReservedBy,
    DateTime StartTime,
    DateTime EndTime,
    string Status);

public sealed record GetFacilityReservationsQuery : IRequest<IReadOnlyList<FacilityReservationDto>>;

public sealed class GetFacilityReservationsQueryHandler
    : IRequestHandler<GetFacilityReservationsQuery, IReadOnlyList<FacilityReservationDto>>
{
    private readonly IFacilityReservationRepository _repository;

    public GetFacilityReservationsQueryHandler(IFacilityReservationRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<FacilityReservationDto>> Handle(
        GetFacilityReservationsQuery request,
        CancellationToken cancellationToken)
    {
        var reservations = await _repository.GetAllAsync(cancellationToken);
        return reservations
            .Select(r => new FacilityReservationDto(
                r.Id,
                r.RoomName,
                r.ReservedBy,
                r.StartTime,
                r.EndTime,
                r.Status))
            .ToList();
    }
}
