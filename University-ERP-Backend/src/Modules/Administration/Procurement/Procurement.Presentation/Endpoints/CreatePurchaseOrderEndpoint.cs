namespace Procurement.Presentation.Endpoints;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Procurement.Application.Features.CreatePurchaseOrder;
using Procurement.Application.Features.GetPurchaseOrders;

[ApiController]
[Route("api/v1/procurement/orders")]
public sealed class CreatePurchaseOrderEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public CreatePurchaseOrderEndpoint(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PurchaseOrderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var orders = await _sender.Send(new GetPurchaseOrdersQuery(), cancellationToken);
        return Ok(orders);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreatePurchaseOrderCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { orderId = result.Value, status = "PendingApproval" })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}
