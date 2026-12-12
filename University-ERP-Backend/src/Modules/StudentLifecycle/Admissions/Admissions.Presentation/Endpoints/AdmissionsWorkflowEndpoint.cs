namespace Admissions.Presentation.Endpoints;

using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Admissions.Application.Features.VerifyDocuments;
using Admissions.Application.Features.EvaluateApplication;
using Admissions.Application.Features.CompleteInterview;
using Admissions.Application.Features.ActivateEnrollment;
using System.Threading;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/admissions")]
public sealed class AdmissionsWorkflowEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public AdmissionsWorkflowEndpoint(ISender sender) => _sender = sender;

    [HttpPost("{id}/verify-and-forward")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VerifyAndForward([FromRoute] string id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new VerifyDocumentsCommand(id), cancellationToken);
        if (result.IsFailure) return NotFound(result.Error);
        return Ok();
    }

    [HttpPost("{id}/complete-interview")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompleteInterview(
        [FromRoute] string id,
        [FromBody] CompleteInterviewRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new CompleteInterviewCommand(id, request?.Remarks ?? string.Empty), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == "Admissions.NotFound"
                ? NotFound(result.Error)
                : BadRequest(result.Error);
        }

        return Ok(new { success = true, newStatus = "UnderAcademicEvaluation" });
    }

    [HttpPost("{id}/evaluate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EvaluateApplication(
        [FromRoute] string id,
        [FromBody] EvaluateApplicationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new EvaluateApplicationCommand(id, request.Decision, request.Notes ?? ""), cancellationToken);
        if (result.IsFailure) return NotFound(result.Error);
        return Ok();
    }

    [HttpPost("{id}/enroll")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Enroll(
        [FromRoute] string id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ActivateEnrollmentCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == "Admissions.NotFound"
                ? NotFound(result.Error)
                : BadRequest(result.Error);
        }

        return Ok(new { success = true, officialStudentId = result.Value });
    }
}

public sealed record EvaluateApplicationRequest(string Decision, string Notes);
public sealed record CompleteInterviewRequest(string? Remarks);
