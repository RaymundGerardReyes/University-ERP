namespace AssetManagement.Application.Features.RegisterAsset;

using System;
using System.Threading;
using System.Threading.Tasks;
using AssetManagement.Application.Abstractions;
using AssetManagement.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record RegisterAssetCommand(string AssetName, string Category, string SerialNumber, decimal PurchaseValue) : IRequest<Result<Guid>>;

public sealed class RegisterAssetCommandHandler : IRequestHandler<RegisterAssetCommand, Result<Guid>>
{
    private readonly IAssetRepository _repository;

    public RegisterAssetCommandHandler(IAssetRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(RegisterAssetCommand request, CancellationToken cancellationToken)
    {
        var assetResult = Asset.Register(
            request.AssetName,
            request.Category,
            request.SerialNumber,
            request.PurchaseValue);

        if (assetResult.IsFailure)
        {
            return Result<Guid>.Failure(assetResult.Error);
        }

        await _repository.AddAsync(assetResult.Value, cancellationToken);
        return Result<Guid>.Success(assetResult.Value.Id);
    }
}
