namespace LearningManagement.Tests.Regression;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using LearningManagement.Domain.Aggregates;
using LearningManagement.Infrastructure.Persistence;
using LearningManagement.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class LearningManagementPersistenceRegressionTests
{
    [Fact]
    public async Task RepositoryAndOfflineSubmission_PersistAndQueryWithoutNotImplementedException()
    {
        var options = new DbContextOptionsBuilder<LearningManagementDbContext>()
            .UseInMemoryDatabase($"Lms_Wave2A_{Guid.NewGuid()}")
            .Options;

        await using var db = new LearningManagementDbContext(options);
        var assessment = new Assessment { Title = "Algorithms Quiz", DueDateUtc = DateTime.UtcNow.AddDays(3), MaxScore = 100 };
        assessment.UpdateLastModified();
        db.Assessments.Add(assessment);
        await db.SaveChangesAsync();

        var repo = new LearningManagementRepository(db);
        var offlineRepo = new OfflineSubmissionRepository(db);

        (await repo.GetAssessmentByIdAsync(assessment.Id.ToString())).Should().NotBeNull();
        (await repo.GetModulesUpdatedAfterAsync(new List<string>(), DateTime.UtcNow.AddHours(-1))).Should().ContainSingle();
        (await repo.HasBeenProcessedAsync(assessment.Id.ToString())).Should().BeFalse();

        var studentId = Guid.NewGuid();
        await offlineRepo.SaveAssessmentSubmissionAsync(Guid.NewGuid(), assessment.Id, studentId, "{\"q1\":\"A\"}", DateTime.UtcNow);
        // Replay with same (AssessmentId, StudentId) must upsert cleanly without PK violation
        await offlineRepo.SaveAssessmentSubmissionAsync(Guid.NewGuid(), assessment.Id, studentId, "{\"q1\":\"B\"}", DateTime.UtcNow);

        (await repo.HasBeenProcessedAsync(assessment.Id.ToString())).Should().BeTrue();
        var grades = await repo.GetStudentGradesUpdatedAfterAsync(studentId.ToString(), DateTime.UtcNow.AddMinutes(-5));
        grades.Should().ContainSingle(g => g.AssessmentId == assessment.Id && g.AssessmentTitle == "Algorithms Quiz");

        var assignmentId = Guid.NewGuid();
        await offlineRepo.SaveAssignmentSubmissionAsync(Guid.NewGuid(), assignmentId, studentId, "Essay v1", DateTime.UtcNow);
        await offlineRepo.SaveAssignmentSubmissionAsync(Guid.NewGuid(), assignmentId, studentId, "Essay v2", DateTime.UtcNow);
        (await db.OfflineAssignmentSubmissions.CountAsync()).Should().Be(1);
    }
}
