namespace Library.Application.Features.AddCatalogItem;

using System;
using System.Threading;
using System.Threading.Tasks;
using Library.Application.Abstractions;
using Library.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record AddCatalogItemCommand(string Title, string Author, string Isbn, string ItemType) : IRequest<Result<Guid>>;

public sealed class AddCatalogItemCommandHandler : IRequestHandler<AddCatalogItemCommand, Result<Guid>>
{
    private readonly ICatalogItemRepository _repository;

    public AddCatalogItemCommandHandler(ICatalogItemRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(AddCatalogItemCommand request, CancellationToken cancellationToken)
    {
        var itemResult = CatalogItem.Create(request.Title, request.Author, request.Isbn, request.ItemType);
        if (itemResult.IsFailure)
        {
            return Result<Guid>.Failure(itemResult.Error);
        }

        await _repository.AddAsync(itemResult.Value, cancellationToken);
        return Result<Guid>.Success(itemResult.Value.Id);
    }
}
