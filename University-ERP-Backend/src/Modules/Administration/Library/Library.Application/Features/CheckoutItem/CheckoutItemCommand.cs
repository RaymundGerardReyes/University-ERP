namespace Library.Application.Features.CheckoutItem;

using System;
using System.Threading;
using System.Threading.Tasks;
using Library.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record CheckoutItemCommand(Guid ItemId, Guid BorrowerId) : IRequest<Result<bool>>;

public sealed class CheckoutItemCommandHandler : IRequestHandler<CheckoutItemCommand, Result<bool>>
{
    private readonly ICatalogItemRepository _repository;

    public CheckoutItemCommandHandler(ICatalogItemRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<bool>> Handle(CheckoutItemCommand request, CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(request.ItemId, cancellationToken);
        if (item is null)
        {
            return Result<bool>.Failure(new Error("Library.NotFound", $"Catalog item '{request.ItemId}' was not found."));
        }

        var checkoutResult = item.Checkout(request.BorrowerId);
        if (checkoutResult.IsFailure)
        {
            return checkoutResult;
        }

        await _repository.UpdateAsync(item, cancellationToken);
        return Result<bool>.Success(true);
    }
}
