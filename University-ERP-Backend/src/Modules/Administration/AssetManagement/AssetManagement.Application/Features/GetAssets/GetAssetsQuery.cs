namespace AssetManagement.Application.Features.GetAssets;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AssetManagement.Application.Abstractions;
using MediatR;

public sealed record AssetDto(
    Guid Id,
    string Name,
    string Category,
    string SerialNumber,
    decimal Value,
    string Status,
    DateTime AcquiredOnUtc);

public sealed record GetAssetsQuery : IRequest<IReadOnlyList<AssetDto>>;

public sealed class GetAssetsQueryHandler : IRequestHandler<GetAssetsQuery, IReadOnlyList<AssetDto>>
{
    private readonly IAssetRepository _repository;

    public GetAssetsQueryHandler(IAssetRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<AssetDto>> Handle(GetAssetsQuery request, CancellationToken cancellationToken)
    {
        var assets = await _repository.GetAllAsync(cancellationToken);
        return assets
            .Select(a => new AssetDto(
                a.Id,
                a.AssetName,
                a.Category,
                a.SerialNumber,
                a.PurchaseValue,
                a.Status,
                a.AcquiredOnUtc))
            .ToList();
    }
}
