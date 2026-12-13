namespace MessCanteen.Presentation.Endpoints;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MessCanteen.Application.Features.GetCanteenMetrics;
using MessCanteen.Application.Features.ReserveMeal;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v1/canteen/reservations")]
public sealed class ReserveMealEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public ReserveMealEndpoint(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MealReservationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReservations(CancellationToken cancellationToken)
    {
        var reservations = await _sender.Send(new GetMealReservationsQuery(), cancellationToken);
        return Ok(reservations);
    }

    [HttpGet("/api/v1/canteen/metrics")]
    [ProducesResponseType(typeof(CanteenMetricsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMetrics(CancellationToken cancellationToken)
    {
        var metrics = await _sender.Send(new GetCanteenMetricsQuery(), cancellationToken);
        return Ok(metrics);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Reserve([FromBody] ReserveMealCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { reservationId = result.Value, status = "Reserved" })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}
