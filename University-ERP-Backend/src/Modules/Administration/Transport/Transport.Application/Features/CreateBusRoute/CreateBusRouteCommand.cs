namespace Transport.Application.Features.CreateBusRoute;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SharedKernel.Domain.Primitives;
using Transport.Application.Abstractions;
using Transport.Domain.Aggregates;

public sealed record CreateBusRouteCommand(string RouteName, string VehiclePlateNumber, int Capacity) : IRequest<Result<Guid>>;

public sealed class CreateBusRouteCommandHandler : IRequestHandler<CreateBusRouteCommand, Result<Guid>>
{
    private readonly IBusRouteRepository _repository;

    public CreateBusRouteCommandHandler(IBusRouteRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(CreateBusRouteCommand request, CancellationToken cancellationToken)
    {
        if (request.Capacity <= 0)
        {
            return Result<Guid>.Failure(new Error("Transport.InvalidCapacity", "Capacity must be greater than zero."));
        }

        var routeResult = BusRoute.Create(request.RouteName, request.VehiclePlateNumber, request.Capacity);
        if (routeResult.IsFailure)
        {
            return Result<Guid>.Failure(routeResult.Error);
        }

        await _repository.AddAsync(routeResult.Value, cancellationToken);
        return Result<Guid>.Success(routeResult.Value.Id);
    }
}
