namespace Procurement.Application.Features.CreatePurchaseOrder;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Procurement.Application.Abstractions;
using Procurement.Domain.Aggregates;
using SharedKernel.Domain.Primitives;

public sealed record CreatePurchaseOrderCommand(string VendorId, decimal TotalAmount) : IRequest<Result<Guid>>;

public sealed class CreatePurchaseOrderCommandHandler : IRequestHandler<CreatePurchaseOrderCommand, Result<Guid>>
{
    private readonly IPurchaseOrderRepository _repository;

    public CreatePurchaseOrderCommandHandler(IPurchaseOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(CreatePurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var orderResult = PurchaseOrder.Create(request.VendorId, request.TotalAmount);
        if (orderResult.IsFailure)
        {
            return Result<Guid>.Failure(orderResult.Error);
        }

        await _repository.AddAsync(orderResult.Value, cancellationToken);
        return Result<Guid>.Success(orderResult.Value.Id);
    }
}
