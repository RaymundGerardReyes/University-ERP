namespace Finance.Application.Features.IssueInvoice;

using Contracts.IntegrationEvents.Administration;
using Finance.Application.Abstractions;
using Finance.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Threading;
using System.Threading.Tasks;

public sealed record IssueInvoiceCommand(
    Guid StudentId,
    decimal Amount,
    string Description,
    string TermId = "TERM-FALL-2026",
    DateTime? DueDateUtc = null) : IRequest<Result<Guid>>;

public sealed class IssueInvoiceCommandHandler : IRequestHandler<IssueInvoiceCommand, Result<Guid>>
{
    private readonly IStudentBillingRepository _repository;
    private readonly IPublisher? _publisher;

    public IssueInvoiceCommandHandler(IStudentBillingRepository repository, IPublisher? publisher = null)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<Result<Guid>> Handle(IssueInvoiceCommand request, CancellationToken cancellationToken)
    {
        // 1. Invoke the Domain Aggregate factory to validate business invariants
        var billingResult = StudentBilling.IssueInvoice(
            request.StudentId,
            request.Amount,
            request.Description,
            request.TermId,
            request.DueDateUtc);

        // 2. Return early if domain invariants are violated
        if (billingResult.IsFailure)
        {
            return Result<Guid>.Failure(billingResult.Error);
        }

        var billing = billingResult.Value;

        // 3. Persist the valid domain aggregate
        await _repository.AddAsync(billing, cancellationToken);

        // 4. Publish integration event post-commit
        if (_publisher is not null)
        {
            await _publisher.Publish(new InvoiceIssuedIntegrationEvent(
                Guid.NewGuid(),
                DateTime.UtcNow,
                billing.Id,
                billing.StudentId,
                billing.TotalAmount,
                billing.Description),
                cancellationToken);
        }

        // 5. Return success with the new Aggregate ID
        return Result<Guid>.Success(billing.Id);
    }
}
