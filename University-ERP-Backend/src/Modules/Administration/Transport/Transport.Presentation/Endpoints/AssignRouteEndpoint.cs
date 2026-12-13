namespace Transport.Presentation.Endpoints;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Transport.Application.Features.AssignRoute;
using Transport.Application.Features.CreateBusRoute;
using Transport.Application.Features.GetFleetStatus;

[ApiController]
[Route("api/v1/transport/routes")]
public sealed class AssignRouteEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public AssignRouteEndpoint(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BusRouteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoutes(CancellationToken cancellationToken)
    {
        var routes = await _sender.Send(new GetBusRoutesQuery(), cancellationToken);
        return Ok(routes);
    }

    [HttpGet("/api/v1/transport/status")]
    [ProducesResponseType(typeof(FleetStatusDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFleetStatus(CancellationToken cancellationToken)
    {
        var status = await _sender.Send(new GetFleetStatusQuery(), cancellationToken);
        return Ok(status);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateRoute([FromBody] CreateBusRouteCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return result.IsSuccess
            ? Ok(new { routeId = result.Value, status = "Unassigned" })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }

    [HttpPost("{routeId:guid}/assign")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Assign([FromRoute] Guid routeId, [FromBody] AssignRouteRequest payload, CancellationToken cancellationToken)
    {
        var command = new AssignRouteCommand(routeId, payload.DriverId);
        var result = await _sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == "Transport.NotFound"
                ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(new
        {
            assignmentId = routeId,
            routeId,
            driverId = payload.DriverId,
            status = "Active"
        });
    }
}

public sealed record AssignRouteRequest(string DriverId);
