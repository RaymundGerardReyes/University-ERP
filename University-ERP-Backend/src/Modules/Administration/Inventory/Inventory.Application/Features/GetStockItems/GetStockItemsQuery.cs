namespace Inventory.Application.Features.GetStockItems;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Inventory.Application.Abstractions;
using MediatR;

public sealed record StockItemDto(
    Guid Id,
    string ItemName,
    string Category,
    int Quantity,
    int ReorderLevel,
    string StorageLocation,
    bool IsLowStock,
    DateTime LastUpdatedUtc);

public sealed record GetStockItemsQuery : IRequest<IReadOnlyList<StockItemDto>>;

public sealed class GetStockItemsQueryHandler : IRequestHandler<GetStockItemsQuery, IReadOnlyList<StockItemDto>>
{
    private readonly IStockItemRepository _repository;

    public GetStockItemsQueryHandler(IStockItemRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<StockItemDto>> Handle(GetStockItemsQuery request, CancellationToken cancellationToken)
    {
        var items = await _repository.GetAllAsync(cancellationToken);
        return items
            .Select(i => new StockItemDto(
                i.Id,
                i.ItemName,
                i.Category,
                i.Quantity,
                i.ReorderLevel,
                i.StorageLocation,
                i.Quantity <= i.ReorderLevel,
                i.LastUpdatedUtc))
            .ToList();
    }
}
