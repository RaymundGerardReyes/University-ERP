namespace Payroll.Presentation.Endpoints;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Payroll.Application.Features.GetPayslips;

[ApiController]
[Route("api/v1/payroll")]
public sealed class PayrollRunsEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public PayrollRunsEndpoint(ISender sender) => _sender = sender;

    [HttpGet("records")]
    [ProducesResponseType(typeof(IEnumerable<PayrollRecordDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPayrollRecords([FromQuery] string? payPeriod, CancellationToken cancellationToken)
    {
        var records = await _sender.Send(new GetPayslipsQuery(payPeriod), cancellationToken);
        return Ok(records);
    }

    [HttpGet("runs")]
    [ProducesResponseType(typeof(IEnumerable<PayrollRecordDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPayrollRuns(CancellationToken cancellationToken)
    {
        var runs = await _sender.Send(new GetPayslipsQuery(), cancellationToken);
        return Ok(runs);
    }
}
