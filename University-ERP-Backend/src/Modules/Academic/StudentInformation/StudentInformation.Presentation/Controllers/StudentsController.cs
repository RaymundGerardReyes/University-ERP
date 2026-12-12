namespace StudentInformation.Presentation.Controllers;

using MediatR;
using Microsoft.AspNetCore.Mvc;
using StudentInformation.Application.Features.EnrollStudent;
using StudentInformation.Application.Features.Graduation;
using StudentInformation.Application.Features.UpdateContactInfo;
using StudentInformation.Presentation.Contracts;

/// <summary>
/// REST API Controller for StudentInformation operations.
/// </summary>
[ApiController]
[Route("api/v1/students")]
public sealed class StudentsController : ControllerBase
{
    private readonly ISender _sender;

    public StudentsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Enrolls a new student into the system.
    /// </summary>
    [HttpPost("enroll")]
    public async Task<IActionResult> EnrollStudent(
        [FromBody] EnrollStudentRequest request,
        CancellationToken cancellationToken)
    {
        var command = new EnrollStudentCommand(
            request.IdentityUserId,
            request.EnrollmentNumber);

        var result = await _sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(new { studentId = result.Value.Value });
    }

    [HttpPatch("{studentId:guid}/contact")]
    public async Task<IActionResult> UpdateContactInfo(
        [FromRoute] Guid studentId,
        [FromBody] UpdateContactRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new UpdateContactInfoCommand(studentId, request.PhoneNumber, request.EmergencyContactName, request.EmergencyContactNumber),
            cancellationToken);

        return result.IsSuccess
            ? Ok(new { success = result.Value })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }

    [HttpGet("graduation/clearances/pending")]
    public async Task<IActionResult> GetPendingGraduationClearances(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetPendingClearancesQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("graduation/{studentId}/review")]
    public async Task<IActionResult> ReviewGraduationClearance([FromRoute] string studentId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ReviewClearanceCommand(studentId), cancellationToken);
        return result.IsSuccess
            ? Ok(new { success = result.Value })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }

    [HttpPost("graduation/{studentId}/approve")]
    public async Task<IActionResult> ApproveGraduation([FromRoute] string studentId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ApproveGraduationCommand(studentId), cancellationToken);
        return result.IsSuccess
            ? Ok(new { success = result.Value })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}

public sealed record UpdateContactRequest(string PhoneNumber, string EmergencyContactName, string EmergencyContactNumber);
