namespace Transport.Application.Features.AssignRoute;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SharedKernel.Domain.Primitives;
using Transport.Application.Abstractions;

public sealed record AssignRouteCommand(Guid RouteId, string DriverId) : IRequest<Result<Guid>>;

public sealed class AssignRouteCommandHandler : IRequestHandler<AssignRouteCommand, Result<Guid>>
{
    private readonly IBusRouteRepository _repository;

    public AssignRouteCommandHandler(IBusRouteRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(AssignRouteCommand request, CancellationToken cancellationToken)
    {
        var route = await _repository.GetByIdAsync(request.RouteId, cancellationToken);
        if (route is null)
        {
            return Result<Guid>.Failure(new Error("Transport.NotFound", $"Bus route '{request.RouteId}' was not found."));
        }

        var assignResult = route.AssignDriver(request.DriverId);
        if (assignResult.IsFailure)
        {
            return Result<Guid>.Failure(assignResult.Error);
        }

        await _repository.UpdateAsync(route, cancellationToken);
        return Result<Guid>.Success(route.Id);
    }
}
