namespace LearningManagement.Infrastructure.Repositories;

using LearningManagement.Application.Abstractions;
using LearningManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

public sealed class OfflineSubmissionRepository : IOfflineSubmissionRepository
{
    private readonly LearningManagementDbContext _context;

    public OfflineSubmissionRepository(LearningManagementDbContext context)
    {
        _context = context;
    }

    public async Task SaveAssessmentSubmissionAsync(
        Guid submissionId,
        Guid assessmentId,
        Guid studentId,
        string answersJson,
        DateTime submittedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var existing = await _context.OfflineAssessmentSubmissions
            .FirstOrDefaultAsync(s => s.AssessmentId == assessmentId && s.StudentId == studentId, cancellationToken);

        var submittedOffset = new DateTimeOffset(DateTime.SpecifyKind(submittedAtUtc, DateTimeKind.Utc));
        if (existing is null)
        {
            await _context.OfflineAssessmentSubmissions.AddAsync(new OfflineAssessmentSubmissionEntity
            {
                AssessmentId = assessmentId,
                StudentId = studentId,
                CourseCode = "LMS",
                ModuleTitle = $"Assessment-{assessmentId.ToString()[..8]}",
                AnswersJson = answersJson,
                SubmittedAtUtc = submittedOffset,
                IngestedAtUtc = DateTimeOffset.UtcNow
            }, cancellationToken);
        }
        else
        {
            existing.AnswersJson = answersJson;
            existing.SubmittedAtUtc = submittedOffset;
            existing.IngestedAtUtc = DateTimeOffset.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAssignmentSubmissionAsync(
        Guid submissionId,
        Guid assignmentId,
        Guid studentId,
        string essayContent,
        DateTime submittedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var existing = await _context.OfflineAssignmentSubmissions
            .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, cancellationToken);

        var submittedOffset = new DateTimeOffset(DateTime.SpecifyKind(submittedAtUtc, DateTimeKind.Utc));
        if (existing is null)
        {
            await _context.OfflineAssignmentSubmissions.AddAsync(new OfflineAssignmentSubmissionEntity
            {
                AssignmentId = assignmentId,
                StudentId = studentId,
                CourseCode = "LMS",
                AssignmentTitle = $"Assignment-{assignmentId.ToString()[..8]}",
                EssayContent = essayContent,
                SubmittedAtUtc = submittedOffset,
                IngestedAtUtc = DateTimeOffset.UtcNow
            }, cancellationToken);
        }
        else
        {
            existing.EssayContent = essayContent;
            existing.SubmittedAtUtc = submittedOffset;
            existing.IngestedAtUtc = DateTimeOffset.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}