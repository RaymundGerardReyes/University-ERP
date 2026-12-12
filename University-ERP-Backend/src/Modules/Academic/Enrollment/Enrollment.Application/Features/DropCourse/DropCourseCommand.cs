namespace Enrollment.Application.Features.DropCourse;

using MediatR;
using SharedKernel.Domain.Primitives;
using Enrollment.Application.Abstractions;
using System.Threading;
using System.Threading.Tasks;

public sealed record DropCourseCommand(string StudentId, string RegistrationLineItemId, string Reason) : IRequest<Result<bool>>;

public sealed class DropCourseCommandHandler : IRequestHandler<DropCourseCommand, Result<bool>>
{
    private readonly ITermRegistrationRepository _repository;
    private readonly IPublisher? _publisher;

    public DropCourseCommandHandler(ITermRegistrationRepository repository, IPublisher? publisher = null)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<Result<bool>> Handle(DropCourseCommand request, CancellationToken cancellationToken)
    {
        var registration = await _repository.GetActiveRegistrationAsync(request.StudentId, cancellationToken);
        if (registration == null)
        {
            return Result<bool>.Failure(new Error("Enrollment.NoActiveRegistration", "No active registration found for this student."));
        }

        var dropResult = registration.DropCourse(request.RegistrationLineItemId, request.Reason);
        if (dropResult.IsFailure)
        {
            return dropResult;
        }

        // Persist BEFORE publishing domain events
        await _repository.UpdateAsync(registration, cancellationToken);

        if (_publisher != null)
        {
            foreach (var domainEvent in registration.GetDomainEvents())
            {
                await _publisher.Publish(domainEvent, cancellationToken);
            }
            registration.ClearDomainEvents();
        }

        return Result<bool>.Success(true);
    }
}
