namespace Transport.Application.Features.GetFleetStatus;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Transport.Application.Abstractions;

public sealed record BusRouteDto(
    Guid Id,
    string RouteName,
    string VehiclePlateNumber,
    string DriverId,
    int Capacity,
    string Status,
    DateTime CreatedOnUtc);

public sealed record FleetStatusDto(
    int TotalRoutes,
    int ActiveRoutes,
    int UnassignedRoutes,
    IReadOnlyList<BusRouteDto> Routes);

public sealed record GetFleetStatusQuery : IRequest<FleetStatusDto>;

public sealed record GetBusRoutesQuery : IRequest<IReadOnlyList<BusRouteDto>>;

public sealed class GetFleetStatusQueryHandler : IRequestHandler<GetFleetStatusQuery, FleetStatusDto>
{
    private readonly IBusRouteRepository _repository;

    public GetFleetStatusQueryHandler(IBusRouteRepository repository)
    {
        _repository = repository;
    }

    public async Task<FleetStatusDto> Handle(GetFleetStatusQuery request, CancellationToken cancellationToken)
    {
        var routes = await _repository.GetAllAsync(cancellationToken);
        var dtos = routes
            .Select(r => new BusRouteDto(r.Id, r.RouteName, r.VehiclePlateNumber, r.DriverId, r.Capacity, r.Status, r.CreatedOnUtc))
            .ToList();

        return new FleetStatusDto(
            dtos.Count,
            dtos.Count(r => r.Status == "Active"),
            dtos.Count(r => r.Status != "Active"),
            dtos);
    }
}

public sealed class GetBusRoutesQueryHandler : IRequestHandler<GetBusRoutesQuery, IReadOnlyList<BusRouteDto>>
{
    private readonly IBusRouteRepository _repository;

    public GetBusRoutesQueryHandler(IBusRouteRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<BusRouteDto>> Handle(GetBusRoutesQuery request, CancellationToken cancellationToken)
    {
        var routes = await _repository.GetAllAsync(cancellationToken);
        return routes
            .Select(r => new BusRouteDto(r.Id, r.RouteName, r.VehiclePlateNumber, r.DriverId, r.Capacity, r.Status, r.CreatedOnUtc))
            .ToList();
    }
}
