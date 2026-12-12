namespace Enrollment.Application.Features.AddCourse;

using Enrollment.Application.Abstractions;
using Enrollment.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Threading;
using System.Threading.Tasks;

public sealed record AddCourseCommand(
    string StudentId,
    string SectionId,
    string TermId,
    string CourseCode = "",
    int Credits = 3) : IRequest<Result<Guid>>;

public sealed class AddCourseCommandHandler(ITermRegistrationRepository repository)
    : IRequestHandler<AddCourseCommand, Result<Guid>>
{
    private const int MaxCreditsPerTerm = 24;

    public async Task<Result<Guid>> Handle(AddCourseCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId) ||
            string.IsNullOrWhiteSpace(request.SectionId) ||
            string.IsNullOrWhiteSpace(request.TermId))
        {
            return Result<Guid>.Failure(new Error("Enrollment.InvalidRequest", "StudentId, SectionId, and TermId are required."));
        }

        var credits = request.Credits > 0 ? request.Credits : 3;
        var courseCode = string.IsNullOrWhiteSpace(request.CourseCode) ? request.SectionId : request.CourseCode.Trim();

        var registration = await repository.GetActiveRegistrationAsync(request.StudentId, cancellationToken);
        var isNew = registration is null;
        registration ??= new TermRegistration(Guid.NewGuid(), request.StudentId, request.TermId);

        if (registration.EnrolledCredits + credits > MaxCreditsPerTerm)
        {
            return Result<Guid>.Failure(new Error(
                "Enrollment.CreditLimitExceeded",
                $"Adding {credits} credits would exceed the maximum of {MaxCreditsPerTerm} credits per term."));
        }

        var addResult = registration.AddCourse(request.SectionId, courseCode, credits);
        if (addResult.IsFailure)
        {
            return Result<Guid>.Failure(addResult.Error);
        }

        if (isNew)
            await repository.AddAsync(registration, cancellationToken);
        else
            await repository.UpdateAsync(registration, cancellationToken);

        return Result<Guid>.Success(registration.Id);
    }
}
