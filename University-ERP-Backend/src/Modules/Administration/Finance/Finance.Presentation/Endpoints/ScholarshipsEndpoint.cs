namespace Finance.Presentation.Endpoints;

using Finance.Application.Features.ApplyScholarship;
using Finance.Application.Features.Scholarships;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/finance/scholarships")]
public sealed class ScholarshipsEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public ScholarshipsEndpoint(ISender sender) => _sender = sender;

    [HttpGet("schemes")]
    [ProducesResponseType(typeof(IEnumerable<ScholarshipSchemeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSchemes(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetScholarshipSchemesQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(result.Value.Select(s => new ScholarshipSchemeDto(
            s.Id, s.Name, s.Type, s.DiscountType, s.Value, s.MinGpaRequired, s.Sponsor)).ToList());
    }

    [HttpGet("applications")]
    [ProducesResponseType(typeof(IEnumerable<GrantApplicationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetApplications([FromQuery] string? semesterId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetScholarshipApplicationsQuery(semesterId), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(result.Value.Select(MapApplicationDto).ToList());
    }

    [HttpPost("applications/{applicationId}/approve")]
    [ProducesResponseType(typeof(GrantApplicationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveApplication(
        [FromRoute] string applicationId,
        [FromBody] ApproveApplicationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new ApproveScholarshipApplicationCommand(applicationId, request.ApprovedDiscountAmount),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == "Finance.ScholarshipNotFound"
                ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(MapApplicationDto(result.Value));
    }

    [HttpPost("applications/{applicationId}/reject")]
    [ProducesResponseType(typeof(GrantApplicationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectApplication(
        [FromRoute] string applicationId,
        [FromBody] RejectApplicationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new RejectScholarshipApplicationCommand(applicationId, request.Reason),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == "Finance.ScholarshipNotFound"
                ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(MapApplicationDto(result.Value));
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ScholarshipGrantItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGrants(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetScholarshipGrantsQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(result.Value.Select(g => new ScholarshipGrantItemDto(
            g.Id,
            g.StudentId,
            g.StudentName,
            g.Program,
            g.GrantName,
            g.GrantType,
            g.DiscountAmount,
            g.DiscountPercentage,
            g.VerificationStatus,
            g.ApplicationStatus,
            g.VerifiedBy)).ToList());
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(ScholarshipSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetScholarshipSummaryQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(new ScholarshipSummaryDto(
            result.Value.TotalDisbursedAid,
            result.Value.ActiveRecipients,
            result.Value.PendingVerifications));
    }

    [HttpPost("{grantId}/apply")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApplyGrant(
        [FromRoute] string grantId,
        [FromBody] ApplyGrantRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.StudentId, out var studentId) || studentId == Guid.Empty)
        {
            return BadRequest(new
            {
                code = "Finance.InvalidStudentId",
                message = "A valid student GUID is required."
            });
        }

        var grantType = !string.IsNullOrWhiteSpace(request.GrantType)
            ? request.GrantType
            : (!string.IsNullOrWhiteSpace(request.Semester) ? request.Semester : grantId);

        var result = await _sender.Send(new ApplyScholarshipCommand(studentId, request.Amount, grantType), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == "Finance.NotFound"
                ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(new { success = true, grantId });
    }

    private static GrantApplicationDto MapApplicationDto(Finance.Application.Features.Scholarships.GrantApplicationDto a) =>
        new(
            a.Id,
            a.StudentId,
            a.StudentNumber,
            a.StudentName,
            a.Program,
            a.YearLevel,
            a.SchemeId,
            a.SchemeName,
            a.Sponsor,
            a.DiscountType,
            a.DiscountValue,
            a.AppliedDiscountAmount,
            a.Gpa,
            a.EnrolledUnits,
            a.TuitionFeeTotal,
            a.Status,
            a.SubmittedDate);
}

public sealed record ScholarshipSchemeDto(
    string Id,
    string Name,
    string Type,
    string DiscountType,
    decimal Value,
    decimal MinGpaRequired,
    string Sponsor
);

public sealed record GrantApplicationDto(
    string Id,
    string StudentId,
    string StudentNumber,
    string StudentName,
    string Program,
    int YearLevel,
    string SchemeId,
    string SchemeName,
    string Sponsor,
    string DiscountType,
    decimal DiscountValue,
    decimal AppliedDiscountAmount,
    decimal Gpa,
    int EnrolledUnits,
    decimal TuitionFeeTotal,
    string Status,
    string SubmittedDate
);

public sealed record ScholarshipGrantItemDto(
    string Id,
    string StudentId,
    string StudentName,
    string Program,
    string GrantName,
    string GrantType,
    decimal DiscountAmount,
    decimal DiscountPercentage,
    string VerificationStatus,
    string ApplicationStatus,
    string VerifiedBy
);

public sealed record ScholarshipSummaryDto(decimal TotalDisbursedAid, int ActiveRecipients, int PendingVerifications);
public sealed record ApproveApplicationRequest(decimal ApprovedDiscountAmount);
public sealed record RejectApplicationRequest(string Reason);
public sealed record ApplyGrantRequest(
    string? GrantId,
    string StudentId,
    decimal Amount,
    string? GrantType = null,
    string? Semester = null);
