namespace Finance.Presentation.Endpoints;

using Finance.Application.Features.IssueInvoice;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/finance/invoices")]
public sealed class IssueInvoiceEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public IssueInvoiceEndpoint(ISender sender) => _sender = sender;

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> IssueInvoice([FromBody] IssueInvoiceRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.StudentId, out var studentGuid) || studentGuid == Guid.Empty)
        {
            return BadRequest(new
            {
                code = "Finance.InvalidStudentId",
                message = "A valid student GUID is required."
            });
        }

        var termId = string.IsNullOrWhiteSpace(request.TermId) ? "TERM-FALL-2026" : request.TermId.Trim();
        var rawDueDate = request.DueDateUtc ?? request.DueDate;
        DateTime? dueDateUtc = rawDueDate.HasValue
            ? (rawDueDate.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(rawDueDate.Value, DateTimeKind.Utc)
                : rawDueDate.Value.ToUniversalTime())
            : null;

        var command = new IssueInvoiceCommand(studentGuid, request.Amount, request.Description, termId, dueDateUtc);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { invoiceId = result.Value.ToString(), status = "UNPAID" })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}

public sealed record IssueInvoiceRequest(
    string StudentId,
    decimal Amount,
    string Description,
    string? TermId = null,
    DateTime? DueDate = null,
    DateTime? DueDateUtc = null);
