namespace Finance.Application.Features.SemesterBilling;

using Contracts.IntegrationEvents.Administration;
using Finance.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record FinalizeSemesterAssessmentCommand(string AssessmentId) : IRequest<Result<SemesterInvoiceDto>>;

public sealed class FinalizeSemesterAssessmentCommandHandler
    : IRequestHandler<FinalizeSemesterAssessmentCommand, Result<SemesterInvoiceDto>>
{
    private readonly IStudentBillingRepository _repository;
    private readonly IPublisher? _publisher;

    public FinalizeSemesterAssessmentCommandHandler(IStudentBillingRepository repository, IPublisher? publisher = null)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<Result<SemesterInvoiceDto>> Handle(
        FinalizeSemesterAssessmentCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.AssessmentId))
        {
            return Result<SemesterInvoiceDto>.Failure(new Error(
                "Finance.AssessmentNotFound",
                "Assessment ID is required."));
        }

        Finance.Domain.Aggregates.StudentBilling? found = null;
        if (Guid.TryParse(request.AssessmentId, out var exactId))
        {
            found = await _repository.GetByIdAsync(exactId, cancellationToken);
        }

        if (found is null)
        {
            var normalizedPrefix = request.AssessmentId.StartsWith("ASS-", StringComparison.OrdinalIgnoreCase)
                ? request.AssessmentId[4..]
                : request.AssessmentId;

            if (!string.IsNullOrWhiteSpace(normalizedPrefix))
            {
                var billings = await _repository.GetAllAsync(cancellationToken);
                found = billings.FirstOrDefault(b =>
                    b.Id.ToString().StartsWith(normalizedPrefix, StringComparison.OrdinalIgnoreCase));
            }
        }

        if (found is null)
        {
            return Result<SemesterInvoiceDto>.Failure(new Error(
                "Finance.AssessmentNotFound",
                $"Assessment '{request.AssessmentId}' was not found."));
        }

        var finalizeResult = found.FinalizeAssessment();
        if (finalizeResult.IsFailure)
        {
            return Result<SemesterInvoiceDto>.Failure(finalizeResult.Error);
        }

        await _repository.UpdateAsync(found, cancellationToken);

        if (_publisher is not null)
        {
            await _publisher.Publish(new InvoiceIssuedIntegrationEvent(
                Guid.NewGuid(),
                DateTime.UtcNow,
                found.Id,
                found.StudentId,
                found.TotalAmount,
                found.Description),
                cancellationToken);
        }

        var dueDate = (found.DueDateUtc == default ? found.IssuedOnUtc.AddDays(30) : found.DueDateUtc)
            .ToString("yyyy-MM-dd");

        var normalizedStatus =
            (found.PaidAmount >= found.TotalAmount && found.TotalAmount >= 0m) ||
            found.Status is "PAID" or "FullyPaid" or "Paid" or "Cleared"
                ? "PAID"
                : (found.PaidAmount > 0m || found.Status is "PARTIAL" or "PartiallyPaid"
                    ? "PARTIAL"
                    : "UNPAID");

        return Result<SemesterInvoiceDto>.Success(new SemesterInvoiceDto(
            InvoiceId: $"INV-{found.Id.ToString()[..8]}",
            StudentId: found.StudentId.ToString(),
            TermId: string.IsNullOrWhiteSpace(found.TermId) ? "TERM-FALL-2026" : found.TermId,
            AmountDue: found.TotalAmount,
            AmountPaid: found.PaidAmount,
            DueDate: dueDate,
            Status: normalizedStatus));
    }
}
