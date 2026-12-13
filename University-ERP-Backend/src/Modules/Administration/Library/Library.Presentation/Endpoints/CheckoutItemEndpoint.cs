namespace Library.Presentation.Endpoints;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Library.Application.Features.AddCatalogItem;
using Library.Application.Features.CheckoutItem;
using Library.Application.Features.GetCatalog;
using Library.Application.Features.ReturnItem;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v1/library/catalog")]
public sealed class CheckoutItemEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public CheckoutItemEndpoint(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CatalogItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCatalog(CancellationToken cancellationToken)
    {
        var items = await _sender.Send(new GetCatalogItemsQuery(), cancellationToken);
        return Ok(items);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddItem([FromBody] AddCatalogItemCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { ItemId = result.Value, Status = "Available" })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }

    [HttpPost("{itemId:guid}/checkout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Checkout([FromRoute] Guid itemId, [FromBody] CheckoutItemRequest payload, CancellationToken cancellationToken)
    {
        var command = new CheckoutItemCommand(itemId, payload.BorrowerId);
        var result = await _sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == "Library.NotFound"
                ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(new
        {
            checkoutId = itemId,
            borrowerId = payload.BorrowerId,
            dueDate = DateTime.UtcNow.AddDays(14).ToString("O"),
            status = "CheckedOut"
        });
    }

    [HttpPost("{itemId:guid}/return")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Return([FromRoute] Guid itemId, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ReturnItemCommand(itemId), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == "Library.NotFound"
                ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(new { itemId, status = "Available" });
    }
}

public sealed record CheckoutItemRequest(Guid BorrowerId);
