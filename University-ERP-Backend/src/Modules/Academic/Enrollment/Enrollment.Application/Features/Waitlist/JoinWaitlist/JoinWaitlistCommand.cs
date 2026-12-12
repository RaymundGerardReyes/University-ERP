namespace Enrollment.Application.Features.Waitlist.JoinWaitlist;

using Enrollment.Application.Abstractions;
using Enrollment.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Threading;
using System.Threading.Tasks;

public sealed record JoinWaitlistCommand(
    string StudentId,
    string SectionId,
    string TermId,
    string CourseCode,
    int Credits = 3) : IRequest<Result<Guid>>;

public sealed class JoinWaitlistCommandHandler(IWaitlistRepository waitlistRepository)
    : IRequestHandler<JoinWaitlistCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(JoinWaitlistCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.StudentId) ||
            string.IsNullOrWhiteSpace(request.SectionId) ||
            string.IsNullOrWhiteSpace(request.TermId))
        {
            return Result<Guid>.Failure(new Error("Enrollment.InvalidWaitlistRequest", "StudentId, SectionId, and TermId are required."));
        }

        var entry = new WaitlistEntry(
            Guid.NewGuid(),
            request.StudentId,
            request.SectionId,
            request.TermId,
            string.IsNullOrWhiteSpace(request.CourseCode) ? request.SectionId : request.CourseCode,
            request.Credits > 0 ? request.Credits : 3);

        await waitlistRepository.AddAsync(entry, cancellationToken);
        return Result<Guid>.Success(entry.Id);
    }
}
