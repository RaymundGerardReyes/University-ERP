namespace Examination.Presentation.Endpoints;

using Examination.Application.Features.LogProctoringIncident;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;

public sealed record LogProctoringIncidentRequest(string IncidentDescription);

[ApiController]
[Route("api/v1/academic/examination/sessions")]
public sealed class LogProctoringIncidentEndpoint(ISender sender) : ControllerBase
{
    [HttpPost("{sessionId:guid}/incidents")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LogIncident(
        [FromRoute] Guid sessionId,
        [FromBody] LogProctoringIncidentRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.IncidentDescription))
        {
            return BadRequest(new { error = "Examination.InvalidIncident", message = "IncidentDescription is required." });
        }

        var result = await sender.Send(
            new LogProctoringIncidentCommand(sessionId, request.IncidentDescription),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == "Examination.SessionNotFound"
                ? NotFound(new { error = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Description });
        }

        return Ok(new { success = result.Value, sessionId });
    }
}
