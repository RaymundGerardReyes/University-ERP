namespace Facilities.Presentation.Endpoints;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Facilities.Application.Features.BookFacility;
using Facilities.Application.Features.GetReservations;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v1/facilities/reservations")]
public sealed class BookFacilityEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public BookFacilityEndpoint(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<FacilityReservationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var reservations = await _sender.Send(new GetFacilityReservationsQuery(), cancellationToken);
        return Ok(reservations);
    }

    [HttpPost("book")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Book([FromBody] BookFacilityCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { ReservationId = result.Value, Status = "Confirmed" })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}
