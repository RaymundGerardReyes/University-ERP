namespace Library.Application.Features.GetCatalog;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Library.Application.Abstractions;
using MediatR;

public sealed record CatalogItemDto(
    Guid Id,
    string Title,
    string Author,
    string Isbn,
    string ItemType,
    bool IsAvailable,
    Guid? CurrentBorrowerId);

public sealed record GetCatalogItemsQuery : IRequest<IReadOnlyList<CatalogItemDto>>;

public sealed class GetCatalogItemsQueryHandler : IRequestHandler<GetCatalogItemsQuery, IReadOnlyList<CatalogItemDto>>
{
    private readonly ICatalogItemRepository _repository;

    public GetCatalogItemsQueryHandler(ICatalogItemRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<CatalogItemDto>> Handle(GetCatalogItemsQuery request, CancellationToken cancellationToken)
    {
        var items = await _repository.GetAllAsync(cancellationToken);
        return items
            .Select(i => new CatalogItemDto(
                i.Id,
                i.Title,
                i.Author,
                i.Isbn,
                i.ItemType,
                i.IsAvailable,
                i.CurrentBorrowerId))
            .ToList();
    }
}
