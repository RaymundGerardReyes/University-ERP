namespace LearningManagement.Application.Features.ProcessOfflineAssessmentSubmission;

using MediatR;
using SharedKernel.Domain.Primitives;
using LearningManagement.Application.Abstractions;
using System.Threading;
using System.Threading.Tasks;

public sealed class ProcessOfflineAssessmentSubmissionCommandHandler : IRequestHandler<ProcessOfflineAssessmentSubmissionCommand, Result<bool>>
{
    private readonly IOfflineSubmissionRepository _repository;

    public ProcessOfflineAssessmentSubmissionCommandHandler(IOfflineSubmissionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<bool>> Handle(ProcessOfflineAssessmentSubmissionCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.EncryptedAnswersJson))
        {
            return Result<bool>.Failure(new Error("LMS.EmptyPayload", "The assessment payload cannot be empty."));
        }

        var assessmentId = System.Guid.TryParse(request.AssessmentId, out var aId) ? aId : System.Guid.NewGuid();
        var studentId = System.Guid.TryParse(request.StudentId, out var sId) ? sId : System.Guid.NewGuid();
        var submittedAt = System.DateTime.TryParse(request.SubmittedAtUtc, out var dt) ? dt.ToUniversalTime() : System.DateTime.UtcNow;

        await _repository.SaveAssessmentSubmissionAsync(
            System.Guid.NewGuid(),
            assessmentId,
            studentId,
            request.EncryptedAnswersJson,
            submittedAt,
            cancellationToken);

        return Result<bool>.Success(true);
    }
}