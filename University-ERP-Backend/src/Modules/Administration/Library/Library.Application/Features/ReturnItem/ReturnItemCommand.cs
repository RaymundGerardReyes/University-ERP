namespace Library.Application.Features.ReturnItem;

using System;
using System.Threading;
using System.Threading.Tasks;
using Library.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record ReturnItemCommand(Guid ItemId) : IRequest<Result<bool>>;

public sealed class ReturnItemCommandHandler : IRequestHandler<ReturnItemCommand, Result<bool>>
{
    private readonly ICatalogItemRepository _repository;

    public ReturnItemCommandHandler(ICatalogItemRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<bool>> Handle(ReturnItemCommand request, CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(request.ItemId, cancellationToken);
        if (item is null)
        {
            return Result<bool>.Failure(new Error("Library.NotFound", $"Catalog item '{request.ItemId}' was not found."));
        }

        var returnResult = item.Return();
        if (returnResult.IsFailure)
        {
            return returnResult;
        }

        await _repository.UpdateAsync(item, cancellationToken);
        return Result<bool>.Success(true);
    }
}
