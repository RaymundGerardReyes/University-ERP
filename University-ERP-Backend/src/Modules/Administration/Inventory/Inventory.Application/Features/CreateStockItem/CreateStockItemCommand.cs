namespace Inventory.Application.Features.CreateStockItem;

using System;
using System.Threading;
using System.Threading.Tasks;
using Inventory.Application.Abstractions;
using Inventory.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record CreateStockItemCommand(
    string ItemName,
    string Category,
    int InitialQuantity,
    int ReorderLevel,
    string StorageLocation) : IRequest<Result<Guid>>;

public sealed class CreateStockItemCommandHandler : IRequestHandler<CreateStockItemCommand, Result<Guid>>
{
    private readonly IStockItemRepository _repository;

    public CreateStockItemCommandHandler(IStockItemRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(CreateStockItemCommand request, CancellationToken cancellationToken)
    {
        if (request.InitialQuantity < 0)
        {
            return Result<Guid>.Failure(new Error("Inventory.InvalidQuantity", "Initial quantity cannot be negative."));
        }

        var itemResult = StockItem.Create(
            request.ItemName,
            request.Category,
            request.InitialQuantity,
            request.ReorderLevel,
            request.StorageLocation);

        if (itemResult.IsFailure)
        {
            return Result<Guid>.Failure(itemResult.Error);
        }

        await _repository.AddAsync(itemResult.Value, cancellationToken);
        return Result<Guid>.Success(itemResult.Value.Id);
    }
}
