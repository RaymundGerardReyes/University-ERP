namespace Library.Application.Abstractions;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Library.Domain.Aggregates;

public interface ICatalogItemRepository
{
    Task<CatalogItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CatalogItem>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(CatalogItem item, CancellationToken cancellationToken = default);
    Task UpdateAsync(CatalogItem item, CancellationToken cancellationToken = default);
}
