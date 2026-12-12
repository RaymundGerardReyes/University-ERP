namespace Registrar.Tests.Regression;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Academic.Application.Features.Registrar.GetPendingClearances;
using Academic.Application.Features.Registrar.GetValidationQueue;
using FluentAssertions;
using Registrar.Application.Abstractions;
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
using Xunit;

[Trait("Category", "Regression")]
public sealed class RegistrarHandlersPersistenceRegressionTests
{
    private sealed class InMemoryRegistrarRepository : IRegistrarRepository
    {
        public List<CourseSection> Sections { get; } = new();
        public List<CourseRegistration> Registrations { get; } = new();
        public List<TranscriptRequest> Transcripts { get; } = new();
        public List<GraduationClearance> Clearances { get; } = new();

        public Task<IReadOnlyList<CourseSection>> GetFacultyScheduleAsync(string facultyId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CourseSection>>(
                Guid.TryParse(facultyId, out var id) ? Sections.Where(s => s.FacultyId == id).ToList() : Array.Empty<CourseSection>());

        public Task<CourseSection?> GetCourseSectionByIdAsync(string sectionId, CancellationToken ct = default) =>
            Task.FromResult(Sections.FirstOrDefault(s => s.Id == sectionId));

        public Task UpdateCourseSectionAsync(CourseSection section, CancellationToken ct = default) => Task.CompletedTask;

        public Task AddCourseRegistrationAsync(CourseRegistration registration, CancellationToken ct = default)
        {
            Registrations.Add(registration);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<CourseRegistration>> GetPendingCourseRegistrationsAsync(Guid studentId, string academicTerm, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CourseRegistration>>(
                Registrations.Where(r => r.StudentId == studentId && r.AcademicTerm == academicTerm && r.RegistrationStatus == "PendingValidation").ToList());

        public Task<IReadOnlyList<CourseRegistration>> GetPendingValidationQueueAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CourseRegistration>>(
                Registrations.Where(r => r.RegistrationStatus == "PendingValidation").ToList());

        public Task UpdateCourseRegistrationsAsync(IEnumerable<CourseRegistration> registrations, CancellationToken ct = default) => Task.CompletedTask;

        public Task AddTranscriptRequestAsync(TranscriptRequest request, CancellationToken ct = default)
        {
            Transcripts.Add(request);
            return Task.CompletedTask;
        }

        public Task<TranscriptRequest?> GetTranscriptRequestByIdAsync(Guid requestId, CancellationToken ct = default) =>
            Task.FromResult(Transcripts.FirstOrDefault(t => t.Id == requestId));

        public Task<IReadOnlyList<TranscriptRequest>> GetTranscriptRequestsAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TranscriptRequest>>(Transcripts.ToList());

        public Task UpdateTranscriptRequestAsync(TranscriptRequest request, CancellationToken ct = default) => Task.CompletedTask;

        public Task<GraduationClearance?> GetGraduationClearanceByIdAsync(Guid clearanceId, CancellationToken ct = default) =>
            Task.FromResult(Clearances.FirstOrDefault(c => c.Id == clearanceId));

        public Task<GraduationClearance?> GetGraduationClearanceByStudentIdAsync(Guid studentId, CancellationToken ct = default) =>
            Task.FromResult(Clearances.FirstOrDefault(c => c.StudentId == studentId));

        public Task<IReadOnlyList<GraduationClearance>> GetPendingGraduationClearancesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GraduationClearance>>(
                Clearances.Where(c => c.ClearanceStatus != "Cleared_For_Graduation").ToList());

        public Task<IReadOnlyList<GraduationClearance>> GetAllGraduationClearancesAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GraduationClearance>>(Clearances.ToList());

        public Task AddGraduationClearanceAsync(GraduationClearance clearance, CancellationToken ct = default)
        {
            Clearances.Add(clearance);
            return Task.CompletedTask;
        }

        public Task UpdateGraduationClearanceAsync(GraduationClearance clearance, CancellationToken ct = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task CourseRegistrationLifecycle_PersistsQueueAndValidatesPendingRegistrations()
    {
        var repo = new InMemoryRegistrarRepository();
        var studentId = Guid.NewGuid();

        var registerHandler = new RegisterCourseCommandHandler(repo);
        var queueHandler = new GetEnrollmentValidationQueueQueryHandler(repo);
        var validateHandler = new ValidateEnrollmentCommandHandler(repo);

        var r1 = await registerHandler.Handle(new RegisterCourseCommand(studentId, "CS-101", "2026-1"), CancellationToken.None);
        var r2 = await registerHandler.Handle(new RegisterCourseCommand(studentId, "MATH-101", "2026-1"), CancellationToken.None);
        r1.IsSuccess.Should().BeTrue();
        r2.IsSuccess.Should().BeTrue();

        var queue = await queueHandler.Handle(new GetEnrollmentValidationQueueQuery(), CancellationToken.None);
        queue.Should().ContainSingle(q => q.StudentId == studentId.ToString() && q.EnrolledCredits == 6);

        var validated = await validateHandler.Handle(new ValidateEnrollmentCommand(studentId, "2026-1"), CancellationToken.None);
        validated.IsSuccess.Should().BeTrue();

        var emptyQueue = await queueHandler.Handle(new GetEnrollmentValidationQueueQuery(), CancellationToken.None);
        emptyQueue.Should().BeEmpty();

        var secondValidate = await validateHandler.Handle(new ValidateEnrollmentCommand(studentId, "2026-1"), CancellationToken.None);
        secondValidate.IsFailure.Should().BeTrue();
        secondValidate.Error.Code.Should().Be("Registrar.NoPendingRegistrations");
    }

    [Fact]
    public async Task TranscriptLifecycle_PersistsListsApprovesAndRejectsDuplicateOrMissing()
    {
        var repo = new InMemoryRegistrarRepository();
        var studentId = Guid.NewGuid();

        var requestHandler = new RequestTranscriptCommandHandler(repo);
        var listHandler = new GetTranscriptRequestsQueryHandler(repo);
        var processHandler = new ProcessTranscriptRequestCommandHandler(repo);

        var invalid = await requestHandler.Handle(new RequestTranscriptCommand(studentId, ""), CancellationToken.None);
        invalid.IsFailure.Should().BeTrue();

        var created = await requestHandler.Handle(new RequestTranscriptCommand(studentId, "Graduate School"), CancellationToken.None);
        created.IsSuccess.Should().BeTrue();

        var list = await listHandler.Handle(new GetTranscriptRequestsQuery(), CancellationToken.None);
        list.Should().ContainSingle(t => t.Id == created.Value.ToString() && t.Status == "Pending_Clearance");

        var missing = await processHandler.Handle(new ProcessTranscriptRequestCommand(Guid.NewGuid()), CancellationToken.None);
        missing.Error.Code.Should().Be("Registrar.NotFound");

        var approved = await processHandler.Handle(new ProcessTranscriptRequestCommand(created.Value), CancellationToken.None);
        approved.IsSuccess.Should().BeTrue();

        var duplicate = await processHandler.Handle(new ProcessTranscriptRequestCommand(created.Value), CancellationToken.None);
        duplicate.Error.Code.Should().Be("Registrar.InvalidStatus");
    }

    [Fact]
    public async Task GraduationClearanceAndHonors_EnforcesPersistenceAndClearanceBeforeHonors()
    {
        var repo = new InMemoryRegistrarRepository();
        var studentId = Guid.NewGuid();
        var clearance = GraduationClearance.Initiate(studentId, "BSCS").Value;
        await repo.AddGraduationClearanceAsync(clearance);

        var pendingHandler = new GetPendingClearancesQueryHandler(repo);
        var evalClearanceHandler = new EvaluateGraduationClearanceCommandHandler(repo);
        var evalCandidateHandler = new EvaluateCandidateCommandHandler(repo);
        var candidatesHandler = new GetGraduationCandidatesQueryHandler(repo);

        (await pendingHandler.Handle(new GetPendingClearancesQuery(), CancellationToken.None)).Should().ContainSingle();

        // Uncleared student cannot compute honors
        var premature = await evalCandidateHandler.Handle(new EvaluateCandidateCommand(studentId, 1.15m), CancellationToken.None);
        premature.Error.Code.Should().Be("Registrar.NotCleared");

        // Evaluate with unpaid balance fails and marks Deficient
        var deficient = await evalClearanceHandler.Handle(new EvaluateGraduationClearanceCommand(clearance.Id, true, false), CancellationToken.None);
        deficient.Error.Code.Should().Be("Registrar.ClearanceFailed");
        clearance.ClearanceStatus.Should().Be("Deficient");

        // Evaluate cleared -> honors succeeds
        var cleared = await evalClearanceHandler.Handle(new EvaluateGraduationClearanceCommand(clearance.Id, true, true), CancellationToken.None);
        cleared.IsSuccess.Should().BeTrue();
        (await pendingHandler.Handle(new GetPendingClearancesQuery(), CancellationToken.None)).Should().BeEmpty();

        var honors = await evalCandidateHandler.Handle(new EvaluateCandidateCommand(studentId, 1.18m), CancellationToken.None);
        honors.IsSuccess.Should().BeTrue();

        var candidates = await candidatesHandler.Handle(new GetGraduationCandidatesQuery(), CancellationToken.None);
        candidates.Should().ContainSingle(c => c.Status == "Cleared_For_Graduation" && c.LatinHonors == "Summa Cum Laude" && c.Gpa == 1.18m);
    }

    [Fact]
    public async Task LockSectionGrades_PersistsLockAndRejectsMissingOrAlreadyLocked()
    {
        var repo = new InMemoryRegistrarRepository();
        repo.Sections.Add(new CourseSection("SEC-CS101", "CS-101", "MWF 09:00", "Room 101", Guid.NewGuid()));

        var handler = new LockSectionGradesCommandHandler(repo);

        (await handler.Handle(new LockSectionGradesCommand("MISSING"), CancellationToken.None)).Error.Code.Should().Be("Registrar.NotFound");
        (await handler.Handle(new LockSectionGradesCommand("SEC-CS101"), CancellationToken.None)).IsSuccess.Should().BeTrue();
        (await handler.Handle(new LockSectionGradesCommand("SEC-CS101"), CancellationToken.None)).Error.Code.Should().Be("Registrar.GradesAlreadyLocked");
    }
}
