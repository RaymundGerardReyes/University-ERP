namespace Enrollment.Application.Features.Waitlist.PromoteWaitlist;

using MediatR;
using SharedKernel.Domain.Primitives;
using Enrollment.Application.Abstractions;
using System.Threading;
using System.Threading.Tasks;

public sealed record PromoteWaitlistCommand(string SectionId, string TermId) : IRequest<Result<bool>>;

public sealed class PromoteWaitlistCommandHandler : IRequestHandler<PromoteWaitlistCommand, Result<bool>>
{
    private readonly IWaitlistRepository _waitlistRepository;
    private readonly ITermRegistrationRepository _registrationRepository;
    private readonly IPublisher? _publisher;

    public PromoteWaitlistCommandHandler(
        IWaitlistRepository waitlistRepository,
        ITermRegistrationRepository registrationRepository,
        IPublisher? publisher = null)
    {
        _waitlistRepository = waitlistRepository;
        _registrationRepository = registrationRepository;
        _publisher = publisher;
    }

    public async Task<Result<bool>> Handle(PromoteWaitlistCommand request, CancellationToken cancellationToken)
    {
        var nextInLine = await _waitlistRepository.GetNextPendingEntryAsync(request.SectionId, request.TermId, cancellationToken);
        if (nextInLine == null)
        {
            return Result<bool>.Success(true);
        }

        var registration = await _registrationRepository.GetActiveRegistrationAsync(nextInLine.StudentId, cancellationToken);
        if (registration != null)
        {
            var addResult = registration.AddCourse(nextInLine.SectionId, nextInLine.CourseCode, nextInLine.Credits);
            if (addResult.IsFailure)
            {
                return addResult;
            }
        }

        var promoteResult = nextInLine.Promote();
        if (promoteResult.IsFailure)
        {
            return promoteResult;
        }

        await _waitlistRepository.UpdateAsync(nextInLine, cancellationToken);
        if (registration != null)
        {
            await _registrationRepository.UpdateAsync(registration, cancellationToken);
        }

        if (_publisher != null)
        {
            foreach (var domainEvent in nextInLine.GetDomainEvents())
            {
                await _publisher.Publish(domainEvent, cancellationToken);
            }
            nextInLine.ClearDomainEvents();
        }

        return Result<bool>.Success(true);
    }
}
