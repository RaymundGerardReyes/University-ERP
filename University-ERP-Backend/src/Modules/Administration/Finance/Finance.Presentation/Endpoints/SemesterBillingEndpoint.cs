namespace Finance.Presentation.Endpoints;

using Finance.Application.Features.SemesterBilling;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/finance/semester-billing")]
public sealed class SemesterBillingEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public SemesterBillingEndpoint(ISender sender) => _sender = sender;

    [HttpGet("assessments/pending")]
    [ProducesResponseType(typeof(IEnumerable<SemesterAssessmentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingAssessments([FromQuery] string? termId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetPendingSemesterAssessmentsQuery(termId), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(result.Value.Select(a => new SemesterAssessmentDto(
            a.AssessmentId,
            a.StudentId,
            a.TermId,
            a.TotalAssessed,
            a.Breakdown.Select(c => new AssessmentCategoryDto(c.Category, c.Amount)).ToList(),
            a.Status,
            a.AssessedAtUtc)).ToList());
    }

    [HttpPost("assessments/{assessmentId}/finalize")]
    [ProducesResponseType(typeof(SemesterInvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> FinalizeAssessment([FromRoute] string assessmentId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new FinalizeSemesterAssessmentCommand(assessmentId), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == "Finance.AssessmentNotFound"
                ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(MapInvoiceDto(result.Value));
    }

    [HttpGet("invoices")]
    [ProducesResponseType(typeof(IEnumerable<SemesterInvoiceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTermInvoices([FromQuery] string? termId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetTermInvoicesQuery(termId), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(result.Value.Select(MapInvoiceDto).ToList());
    }

    private static SemesterInvoiceDto MapInvoiceDto(Finance.Application.Features.SemesterBilling.SemesterInvoiceDto i) =>
        new(i.InvoiceId, i.StudentId, i.TermId, i.AmountDue, i.AmountPaid, i.DueDate, i.Status);
}

public sealed record AssessmentCategoryDto(string Category, decimal Amount);

public sealed record SemesterAssessmentDto(
    string AssessmentId,
    string StudentId,
    string TermId,
    decimal TotalAssessed,
    IReadOnlyList<AssessmentCategoryDto> Breakdown,
    string Status,
    string AssessedAtUtc
);

public sealed record SemesterInvoiceDto(
    string InvoiceId,
    string StudentId,
    string TermId,
    decimal AmountDue,
    decimal AmountPaid,
    string DueDate,
    string Status
);
