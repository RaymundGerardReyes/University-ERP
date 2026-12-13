namespace Procurement.Application.Features.GetPurchaseOrders;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Procurement.Application.Abstractions;

public sealed record PurchaseOrderDto(
    Guid Id,
    string VendorId,
    decimal TotalAmount,
    string Status,
    DateTime RequestedOnUtc);

public sealed record GetPurchaseOrdersQuery : IRequest<IReadOnlyList<PurchaseOrderDto>>;

public sealed class GetPurchaseOrdersQueryHandler : IRequestHandler<GetPurchaseOrdersQuery, IReadOnlyList<PurchaseOrderDto>>
{
    private readonly IPurchaseOrderRepository _repository;

    public GetPurchaseOrdersQueryHandler(IPurchaseOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<PurchaseOrderDto>> Handle(GetPurchaseOrdersQuery request, CancellationToken cancellationToken)
    {
        var orders = await _repository.GetAllAsync(cancellationToken);
        return orders
            .Select(o => new PurchaseOrderDto(
                o.Id,
                o.VendorId,
                o.TotalAmount,
                o.Status,
                o.RequestedOnUtc))
            .ToList();
    }
}
