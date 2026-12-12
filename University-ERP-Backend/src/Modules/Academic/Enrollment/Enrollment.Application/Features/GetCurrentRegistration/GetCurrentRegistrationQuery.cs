namespace Enrollment.Application.Features.GetCurrentRegistration;

using Enrollment.Application.Abstractions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed record RegistrationLineItemDto(
    string Id,
    string SectionId,
    string CourseCode,
    int Credits,
    string Status,
    string? DropReason);

public sealed record CurrentRegistrationDto(
    string RegistrationId,
    string StudentId,
    string TermId,
    string Status,
    int EnrolledCredits,
    IReadOnlyList<RegistrationLineItemDto> Courses);

public sealed record GetCurrentRegistrationQuery(string StudentId) : IRequest<CurrentRegistrationDto?>;

public sealed class GetCurrentRegistrationQueryHandler(ITermRegistrationRepository repository)
    : IRequestHandler<GetCurrentRegistrationQuery, CurrentRegistrationDto?>
{
    public async Task<CurrentRegistrationDto?> Handle(GetCurrentRegistrationQuery request, CancellationToken cancellationToken)
    {
        var registration = await repository.GetActiveRegistrationAsync(request.StudentId, cancellationToken);
        if (registration is null)
        {
            return null;
        }

        return new CurrentRegistrationDto(
            registration.Id.ToString(),
            registration.StudentId,
            registration.TermId,
            registration.Status,
            registration.EnrolledCredits,
            registration.LineItems.Select(li => new RegistrationLineItemDto(
                li.Id.ToString(),
                li.SectionId,
                li.CourseCode,
                li.Credits,
                li.Status,
                li.DropReason)).ToList());
    }
}
