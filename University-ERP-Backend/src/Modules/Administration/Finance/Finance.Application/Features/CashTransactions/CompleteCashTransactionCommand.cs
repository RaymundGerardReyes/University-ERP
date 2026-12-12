namespace Finance.Application.Features.CashTransactions;

using System;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Administration;
using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record CompleteCashTransactionCommand(string Token) : IRequest<Result<bool>>;

public sealed class CompleteCashTransactionCommandHandler : IRequestHandler<CompleteCashTransactionCommand, Result<bool>>
{
    private readonly ICashTransactionRepository _repository;
    private readonly IPublisher? _publisher;

    public CompleteCashTransactionCommandHandler(
        ICashTransactionRepository repository,
        IPublisher? publisher = null)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<Result<bool>> Handle(CompleteCashTransactionCommand request, CancellationToken cancellationToken)
    {
        var transaction = await _repository.GetByTokenAsync(request.Token, cancellationToken);

        if (transaction == null)
        {
            return Result<bool>.Failure(new Error("CashTransaction.NotFound", "Transaction token not found."));
        }

        var completeResult = transaction.Complete();

        if (completeResult.IsFailure)
        {
            return completeResult;
        }

        await _repository.SaveChangesAsync(cancellationToken);

        if (_publisher is not null)
        {
            await _publisher.Publish(new PaymentVerifiedIntegrationEvent(
                Guid.NewGuid(),
                DateTime.UtcNow,
                transaction.ReferenceId,
                transaction.ReferenceId,
                transaction.Amount,
                "PHP",
                transaction.TransactionToken,
                DateTime.UtcNow
            ), cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}
