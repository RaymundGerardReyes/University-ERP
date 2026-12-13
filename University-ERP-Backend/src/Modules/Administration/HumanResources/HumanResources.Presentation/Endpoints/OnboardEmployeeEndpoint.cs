namespace HumanResources.Presentation.Endpoints;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HumanResources.Application.Features.GetEmployees;
using HumanResources.Application.Features.OnboardEmployee;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v1/hr/employees")]
public sealed class OnboardEmployeeEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public OnboardEmployeeEndpoint(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var employees = await _sender.Send(new GetEmployeesQuery(), cancellationToken);
        return Ok(employees);
    }

    [HttpPost("onboard")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Onboard([FromBody] OnboardEmployeeCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { EmployeeId = result.Value, Status = "Active" })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}
