namespace Examination.Application.Features.PublishExamResult;

using Contracts.IntegrationEvents.Academic;
using Examination.Application.Abstractions;
using Examination.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// CQRS Command to finalize a grade, persist it, and publish ExamResultPublishedIntegrationEvent.
/// </summary>
public sealed record PublishExamResultCommand(
    Guid AssessmentId,
    Guid StudentId,
    string CourseCode,
    decimal Score,
    string Grade
) : IRequest<Result<bool>>;

public sealed class PublishExamResultCommandHandler(
    IExaminationRepository? repository = null,
    IPublisher? publisher = null) : IRequestHandler<PublishExamResultCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(PublishExamResultCommand request, CancellationToken cancellationToken)
    {
        var graded = ExamResult.GradeAssessment(request.AssessmentId, request.StudentId, request.Score, request.Grade);
        if (graded.IsFailure)
        {
            return Result<bool>.Failure(graded.Error);
        }

        var examResult = graded.Value;
        examResult.Publish();

        if (repository is not null)
        {
            await repository.AddExamResultAsync(examResult, cancellationToken);
        }

        if (publisher is not null)
        {
            await publisher.Publish(new ExamResultPublishedIntegrationEvent(
                Guid.NewGuid(),
                DateTime.UtcNow,
                examResult.Id,
                examResult.AssessmentId,
                examResult.StudentId,
                request.CourseCode,
                examResult.Score,
                examResult.Grade), cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}