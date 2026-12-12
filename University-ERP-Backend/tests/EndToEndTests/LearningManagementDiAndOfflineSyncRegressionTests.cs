namespace UniversityErp.Tests.EndToEnd;

using System;
using System.Threading.Tasks;
using FluentAssertions;
using LearningManagement.Application.Abstractions;
using LearningManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

[Collection(UniversityErpApiCollection.Name)]
[Trait("Category", "EndToEnd")]
[Trait("Category", "Regression")]
public sealed class LearningManagementDiAndOfflineSyncRegressionTests
{
    private readonly UniversityErpApiFactory _factory;

    public LearningManagementDiAndOfflineSyncRegressionTests(UniversityErpApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void Regression_LearningManagementServices_ResolveCleanlyFromApiHostContainer()
    {
        using var scope = _factory.Services.CreateScope();
        var sp = scope.ServiceProvider;

        sp.GetRequiredService<LearningManagementDbContext>().Should().NotBeNull();
        sp.GetRequiredService<LmsDbContext>().Should().NotBeNull();
        sp.GetRequiredService<ICourseSyllabusRepository>().Should().NotBeNull();
        sp.GetRequiredService<ILearningManagementRepository>().Should().NotBeNull();
        sp.GetRequiredService<IOfflineSubmissionRepository>().Should().NotBeNull();
        sp.GetRequiredService<IScheduleTokenVerifier>().Should().NotBeNull();
    }

    [Fact]
    public async Task Regression_OfflineSubmissionTables_SupportMultipleStudentsPerAssessmentAndAssignment()
    {
        var options = new DbContextOptionsBuilder<LearningManagementDbContext>()
            .UseInMemoryDatabase($"Lms_CompositePk_{Guid.NewGuid()}")
            .Options;

        await using var db = new LearningManagementDbContext(options);
        var sharedAssessmentId = Guid.NewGuid();
        var sharedAssignmentId = Guid.NewGuid();
        var studentA = Guid.NewGuid();
        var studentB = Guid.NewGuid();

        db.OfflineAssessmentSubmissions.AddRange(
            new OfflineAssessmentSubmissionEntity { AssessmentId = sharedAssessmentId, StudentId = studentA, CourseCode = "CS101", ModuleTitle = "Mod 1", AnswersJson = "{}", SubmittedAtUtc = DateTimeOffset.UtcNow },
            new OfflineAssessmentSubmissionEntity { AssessmentId = sharedAssessmentId, StudentId = studentB, CourseCode = "CS101", ModuleTitle = "Mod 1", AnswersJson = "{}", SubmittedAtUtc = DateTimeOffset.UtcNow }
        );

        db.OfflineAssignmentSubmissions.AddRange(
            new OfflineAssignmentSubmissionEntity { AssignmentId = sharedAssignmentId, StudentId = studentA, CourseCode = "CS101", AssignmentTitle = "Essay 1", EssayContent = "A", SubmittedAtUtc = DateTimeOffset.UtcNow },
            new OfflineAssignmentSubmissionEntity { AssignmentId = sharedAssignmentId, StudentId = studentB, CourseCode = "CS101", AssignmentTitle = "Essay 1", EssayContent = "B", SubmittedAtUtc = DateTimeOffset.UtcNow }
        );

        await db.SaveChangesAsync();

        (await db.OfflineAssessmentSubmissions.CountAsync()).Should().Be(2);
        (await db.OfflineAssignmentSubmissions.CountAsync()).Should().Be(2);
    }
}
