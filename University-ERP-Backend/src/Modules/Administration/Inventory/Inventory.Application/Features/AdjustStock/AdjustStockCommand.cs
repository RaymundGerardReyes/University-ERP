namespace Inventory.Application.Features.AdjustStock;

using System;
using System.Threading;
using System.Threading.Tasks;
using Inventory.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record AdjustStockCommand(Guid StockItemId, int Amount, string Reason) : IRequest<Result<AdjustStockResultDto>>;

public sealed record AdjustStockResultDto(Guid StockItemId, int NewQuantity, string Status);

public sealed class AdjustStockCommandHandler : IRequestHandler<AdjustStockCommand, Result<AdjustStockResultDto>>
{
    private readonly IStockItemRepository _repository;

    public AdjustStockCommandHandler(IStockItemRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<AdjustStockResultDto>> Handle(AdjustStockCommand request, CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(request.StockItemId, cancellationToken);
        if (item is null)
        {
            return Result<AdjustStockResultDto>.Failure(
                new Error("Inventory.NotFound", $"Stock item '{request.StockItemId}' was not found."));
        }

        var adjustResult = item.AdjustQuantity(request.Amount);
        if (adjustResult.IsFailure)
        {
            return Result<AdjustStockResultDto>.Failure(adjustResult.Error);
        }

        await _repository.UpdateAsync(item, cancellationToken);
        var status = item.Quantity <= item.ReorderLevel ? "LowStock" : "InStock";
        return Result<AdjustStockResultDto>.Success(new AdjustStockResultDto(item.Id, item.Quantity, status));
    }
}
