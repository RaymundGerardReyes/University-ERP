namespace Inventory.Presentation.Endpoints;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Inventory.Application.Features.AdjustStock;
using Inventory.Application.Features.CreateStockItem;
using Inventory.Application.Features.GetStockItems;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v1/inventory/stock")]
public sealed class AdjustStockEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public AdjustStockEndpoint(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StockItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var items = await _sender.Send(new GetStockItemsQuery(), cancellationToken);
        return Ok(items);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateStockItemCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);
        return result.IsSuccess
            ? Ok(new { stockItemId = result.Value, status = "InStock" })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }

    [HttpPost("{stockItemId:guid}/adjust")]
    [ProducesResponseType(typeof(AdjustStockResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Adjust([FromRoute] Guid stockItemId, [FromBody] AdjustStockRequest payload, CancellationToken cancellationToken)
    {
        var command = new AdjustStockCommand(stockItemId, payload.Amount, payload.Reason);
        var result = await _sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == "Inventory.NotFound"
                ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(result.Value);
    }
}

public sealed record AdjustStockRequest(int Amount, string Reason);
