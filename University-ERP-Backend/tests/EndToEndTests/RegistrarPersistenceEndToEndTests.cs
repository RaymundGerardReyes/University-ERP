namespace UniversityErp.EndToEndTests;

using System;
using System.Threading;
using System.Threading.Tasks;
using Academic.Application.Features.Registrar.GetValidationQueue;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Registrar.Application.Features.EvaluateCandidate;
using Registrar.Application.Features.EvaluateGraduationClearance;
using Registrar.Application.Features.GetGraduationCandidates;
using Registrar.Application.Features.GetTranscriptRequests;
using Registrar.Application.Features.LockSectionGrades;
using Registrar.Application.Features.ProcessTranscriptRequest;
using Registrar.Application.Features.RegisterCourse;
using Registrar.Application.Features.RequestTranscript;
using Registrar.Application.Features.ValidateEnrollment;
using Registrar.Domain.Aggregates;
using Registrar.Infrastructure.Persistence;
using Registrar.Infrastructure.Repositories;
using Xunit;

[Trait("Category", "Regression")]
public sealed class RegistrarPersistenceEndToEndTests
{
    [Fact]
    public async Task RegistrarRepository_EndToEndPersistence_AcrossAllFourAggregates()
    {
        var dbOptions = new DbContextOptionsBuilder<RegistrarDbContext>()
            .UseInMemoryDatabase($"Registrar_E2E_{Guid.NewGuid()}")
            .Options;

        var studentId = Guid.NewGuid();
        Guid transcriptId;
        Guid clearanceId;

        await using (var writeDb = new RegistrarDbContext(dbOptions))
        {
            var repo = new RegistrarRepository(writeDb);

            // 1. Course Registration + Validation
            var regRes = await new RegisterCourseCommandHandler(repo)
                .Handle(new RegisterCourseCommand(studentId, "CS-401", "2026-2"), CancellationToken.None);
            regRes.IsSuccess.Should().BeTrue();

            var queue = await new GetEnrollmentValidationQueueQueryHandler(repo)
                .Handle(new GetEnrollmentValidationQueueQuery(), CancellationToken.None);
            queue.Should().ContainSingle(q => q.StudentId == studentId.ToString());

            var valRes = await new ValidateEnrollmentCommandHandler(repo)
                .Handle(new ValidateEnrollmentCommand(studentId, "2026-2"), CancellationToken.None);
            valRes.IsSuccess.Should().BeTrue();

            // 2. Transcript Request + Approval
            var trRes = await new RequestTranscriptCommandHandler(repo)
                .Handle(new RequestTranscriptCommand(studentId, "Employment Verification"), CancellationToken.None);
            trRes.IsSuccess.Should().BeTrue();
            transcriptId = trRes.Value;

            var procRes = await new ProcessTranscriptRequestCommandHandler(repo)
                .Handle(new ProcessTranscriptRequestCommand(transcriptId), CancellationToken.None);
            procRes.IsSuccess.Should().BeTrue();

            // 3. Graduation Clearance + Latin Honors
            var clearance = GraduationClearance.Initiate(studentId, "BSCS").Value;
            await repo.AddGraduationClearanceAsync(clearance);
            clearanceId = clearance.Id;

            var evalRes = await new EvaluateGraduationClearanceCommandHandler(repo)
                .Handle(new EvaluateGraduationClearanceCommand(clearanceId, true, true), CancellationToken.None);
            evalRes.IsSuccess.Should().BeTrue();

            var honorsRes = await new EvaluateCandidateCommandHandler(repo)
                .Handle(new EvaluateCandidateCommand(studentId, 1.35m), CancellationToken.None);
            honorsRes.IsSuccess.Should().BeTrue();

            // 4. Section Grade Locking
            writeDb.CourseSections.Add(new CourseSection("SEC-CS401-A", "CS-401", "TTH 13:00", "LAB-2", Guid.NewGuid()));
            await writeDb.SaveChangesAsync();

            var lockRes = await new LockSectionGradesCommandHandler(repo)
                .Handle(new LockSectionGradesCommand("SEC-CS401-A"), CancellationToken.None);
            lockRes.IsSuccess.Should().BeTrue();
        }

        // Verify persisted state from a fresh DbContext instance
        await using (var readDb = new RegistrarDbContext(dbOptions))
        {
            var repo = new RegistrarRepository(readDb);

            (await new GetEnrollmentValidationQueueQueryHandler(repo)
                .Handle(new GetEnrollmentValidationQueueQuery(), CancellationToken.None)).Should().BeEmpty();

            var transcripts = await new GetTranscriptRequestsQueryHandler(repo)
                .Handle(new GetTranscriptRequestsQuery(), CancellationToken.None);
            transcripts.Should().ContainSingle(t => t.Id == transcriptId.ToString() && t.Status == "Approved_Ready_For_Printing");

            var candidates = await new GetGraduationCandidatesQueryHandler(repo)
                .Handle(new GetGraduationCandidatesQuery(), CancellationToken.None);
            candidates.Should().ContainSingle(c =>
                c.Id == clearanceId.ToString() &&
                c.Status == "Cleared_For_Graduation" &&
                c.LatinHonors == "Magna Cum Laude");

            var section = await repo.GetCourseSectionByIdAsync("SEC-CS401-A");
            section!.Status.Should().Be("Grades_Locked");
        }
    }
}
