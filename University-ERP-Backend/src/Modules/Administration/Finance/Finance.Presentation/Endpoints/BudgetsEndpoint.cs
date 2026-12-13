namespace Finance.Presentation.Endpoints;

using Finance.Application.Features.Budgets;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/finance/budgets")]
public sealed class BudgetsEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public BudgetsEndpoint(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<DepartmentBudgetDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllBudgets([FromQuery] string? fiscalYear, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetBudgetsQuery(fiscalYear), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(result.Value.Select(MapDto).ToList());
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(BudgetSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBudgetSummary([FromQuery] string? fiscalYear, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetBudgetSummaryQuery(fiscalYear), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(new BudgetSummaryDto(
            result.Value.FiscalYear,
            result.Value.TotalAllocated,
            result.Value.TotalSpent,
            result.Value.TotalRemaining));
    }

    [HttpPost]
    [ProducesResponseType(typeof(DepartmentBudgetDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateBudget([FromBody] CreateBudgetRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateBudgetCommand(
            request.DepartmentCode,
            request.DepartmentName,
            request.FiscalYear,
            request.AllocatedAmount);

        var result = await _sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        var dto = MapDto(result.Value);
        return Created($"/api/v1/finance/budgets/{dto.BudgetId}", dto);
    }

    private static DepartmentBudgetDto MapDto(Finance.Application.Features.Budgets.DepartmentBudgetDto b) =>
        new(
            b.BudgetId,
            b.DepartmentCode,
            b.DepartmentName,
            b.FiscalYear,
            b.AllocatedAmount,
            b.SpentAmount,
            b.RemainingAmount,
            b.Status,
            b.LineItems.Select(li => new BudgetLineItemDto(li.Id, li.Category, li.Allocated, li.Spent, li.Remaining)).ToList());
}

public sealed record BudgetLineItemDto(string Id, string Category, decimal Allocated, decimal Spent, decimal Remaining);

public sealed record DepartmentBudgetDto(
    string BudgetId,
    string DepartmentCode,
    string DepartmentName,
    string FiscalYear,
    decimal AllocatedAmount,
    decimal SpentAmount,
    decimal RemainingAmount,
    string Status,
    IReadOnlyList<BudgetLineItemDto> LineItems
);

public sealed record BudgetSummaryDto(string FiscalYear, decimal TotalAllocated, decimal TotalSpent, decimal TotalRemaining);

public sealed record CreateBudgetRequest(
    string DepartmentCode,
    string DepartmentName,
    string? FiscalYear,
    decimal AllocatedAmount);
