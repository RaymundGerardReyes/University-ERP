namespace LearningManagement.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using LearningManagement.Application.Abstractions;
using LearningManagement.Domain.Aggregates;
using LearningManagement.Infrastructure.Persistence;


public sealed class LearningManagementRepository(LearningManagementDbContext dbContext) : ILearningManagementRepository
{
    public async Task<IReadOnlyList<Assessment>> GetAssessmentsAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Assessments
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ClassPerformance>> GetClassPerformanceAsync(string facultyId, CancellationToken cancellationToken)
    {
        if (Guid.TryParse(facultyId, out var parsedGuid))
        {
            return await dbContext.ClassPerformances
                .AsNoTracking()
                .Where(p => p.FacultyId == parsedGuid)
                .ToListAsync(cancellationToken);
        }
        return new List<ClassPerformance>();
    }

    public async Task<IReadOnlyList<Assessment>> GetModulesUpdatedAfterAsync(List<string> moduleIds, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Assessments
            .AsNoTracking()
            .Where(a => a.LastModifiedUtc > sinceUtc);

        if (moduleIds is { Count: > 0 })
        {
            query = query.Where(a => moduleIds.Contains(a.CourseCode));
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<bool> HasBeenProcessedAsync(string submissionId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(submissionId, out var id))
        {
            return false;
        }

        return await dbContext.OfflineAssessmentSubmissions.AnyAsync(s => s.AssessmentId == id, cancellationToken)
            || await dbContext.OfflineAssignmentSubmissions.AnyAsync(s => s.AssignmentId == id, cancellationToken);
    }

    public async Task<Assessment?> GetAssessmentByIdAsync(string assessmentId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(assessmentId, out var id))
        {
            return null;
        }

        return await dbContext.Assessments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<StudentGradeRecord>> GetStudentGradesUpdatedAfterAsync(string studentId, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(studentId, out var studentGuid))
        {
            return Array.Empty<StudentGradeRecord>();
        }

        var sinceOffset = new DateTimeOffset(DateTime.SpecifyKind(sinceUtc, DateTimeKind.Utc));
        var submissions = await dbContext.OfflineAssessmentSubmissions
            .AsNoTracking()
            .Where(s => s.StudentId == studentGuid && s.IngestedAtUtc > sinceOffset)
            .ToListAsync(cancellationToken);

        if (submissions.Count == 0)
        {
            return Array.Empty<StudentGradeRecord>();
        }

        var assessmentIds = submissions.Select(s => s.AssessmentId).Distinct().ToList();
        var assessments = await dbContext.Assessments
            .AsNoTracking()
            .Where(a => assessmentIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, cancellationToken);

        return submissions.Select(s =>
        {
            assessments.TryGetValue(s.AssessmentId, out var assessment);
            return new StudentGradeRecord
            {
                AssessmentId = s.AssessmentId,
                CourseCode = s.CourseCode,
                AssessmentTitle = assessment?.Title ?? s.ModuleTitle,
                Score = 0,
                MaxScore = assessment?.MaxScore ?? 100,
                FacultyRemarks = "Offline submission ingested; awaiting faculty evaluation.",
                EvaluatedOnUtc = s.IngestedAtUtc.UtcDateTime
            };
        }).ToList();
    }
}
