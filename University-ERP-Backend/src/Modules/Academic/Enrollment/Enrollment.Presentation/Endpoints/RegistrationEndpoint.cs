namespace Enrollment.Presentation.Endpoints;

using Enrollment.Application.Features.AddCourse;
using Enrollment.Application.Features.DropCourse;
using Enrollment.Application.Features.GetCurrentRegistration;
using Enrollment.Application.Features.Waitlist.JoinWaitlist;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/student")]
public sealed class RegistrationEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public RegistrationEndpoint(ISender sender) => _sender = sender;

    [HttpGet("{studentId}/registration/current")]
    [ProducesResponseType(typeof(CurrentRegistrationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrentRegistration([FromRoute] string studentId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetCurrentRegistrationQuery(studentId), cancellationToken);
        return result is null
            ? NotFound(new { code = "Enrollment.NotFound", message = "No active registration found for this student." })
            : Ok(result);
    }

    [HttpPost("{studentId}/registration/add")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddCourse([FromRoute] string studentId, [FromBody] AddCourseRequest payload, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new AddCourseCommand(studentId, payload.SectionId, payload.TermId, payload.CourseCode ?? string.Empty, payload.Credits ?? 3),
            cancellationToken);

        return result.IsSuccess
            ? Ok(new { success = true, registrationId = result.Value, message = "Course added to schedule." })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }

    [HttpPost("{studentId}/registration/drop")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DropCourse([FromRoute] string studentId, [FromBody] DropCourseRequest payload, CancellationToken cancellationToken)
    {
        var command = new DropCourseCommand(studentId, payload.RegistrationLineItemId, payload.Reason ?? "No reason provided");
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { success = true, message = "Course successfully dropped." })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }

    [HttpPost("{studentId}/registration/waitlist")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> JoinWaitlist([FromRoute] string studentId, [FromBody] JoinWaitlistRequest payload, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new JoinWaitlistCommand(studentId, payload.SectionId, payload.TermId, payload.CourseCode ?? payload.SectionId, payload.Credits ?? 3),
            cancellationToken);

        return result.IsSuccess
            ? Ok(new { success = true, waitlistEntryId = result.Value })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}

public sealed record AddCourseRequest(string SectionId, string TermId, string? CourseCode = null, int? Credits = null);
public sealed record DropCourseRequest(string RegistrationLineItemId, string? Reason);
public sealed record JoinWaitlistRequest(string SectionId, string TermId, string? CourseCode = null, int? Credits = null);
