namespace UniversityErp.Tests.EndToEnd;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Academic;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Registrar.Domain.Aggregates;
using StudentInformation.Application.Consumers;
using StudentInformation.Domain.Aggregates;
using StudentInformation.Infrastructure.Persistence;
using StudentInformation.Infrastructure.Repositories;
using Xunit;

[Trait("Category", "EndToEnd")]
public sealed class AssessmentsToAcademicRecordAndGraduationFlow
{
    [Fact]
    public async Task GradesPostedEvent_UpdatesWeightedGpaStanding_AndEnablesGraduationClearance_EndToEnd()
    {
        var dbId = Guid.NewGuid().ToString();
        var studentInfoDb = new StudentInformationDbContext(new DbContextOptionsBuilder<StudentInformationDbContext>()
            .UseInMemoryDatabase($"StudentInfo_GradesFlow_{dbId}").Options);
        var recordRepo = new StudentAcademicRecordRepository(studentInfoDb);

        const string studentId = "STU-2026-9001";
        var record = new StudentAcademicRecord(Guid.NewGuid(), studentId);
        record.AddCourseRecord("SEC-CS401-A", "CS-401", 60);
        record.AddCourseRecord("SEC-CS402-A", "CS-402", 60);
        await recordRepo.AddAsync(record);

        var consumer = new GradesPostedIntegrationEventConsumer(
            recordRepo, NullLogger<GradesPostedIntegrationEventConsumer>.Instance);

        // STEP 1: Post grades for both sections via GradesPostedIntegrationEvent
        await consumer.Handle(new GradesPostedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, "SEC-CS401-A",
            new Dictionary<string, decimal> { [studentId] = 3.50m }), CancellationToken.None);

        await consumer.Handle(new GradesPostedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, "SEC-CS402-A",
            new Dictionary<string, decimal> { [studentId] = 4.00m }), CancellationToken.None);

        // STEP 2: Verify StudentAcademicRecord weighted GPA, units, standing, and graduation approval
        var updatedRecord = await recordRepo.GetByStudentIdAsync(studentId);
        updatedRecord.Should().NotBeNull();
        updatedRecord!.CumulativeGpa.Should().Be(3.75m);
        updatedRecord.TotalEarnedUnits.Should().Be(120);
        updatedRecord.AcademicStanding.Should().Be("GOOD");

        updatedRecord.RequestGraduationClearance(120).IsSuccess.Should().BeTrue();
        updatedRecord.ApproveGraduation().IsSuccess.Should().BeTrue();
        updatedRecord.GraduationStatus.Should().Be("Approved");

        // STEP 3: Registrar graduation clearance + Latin honors verification
        var clearance = GraduationClearance.Initiate(Guid.NewGuid(), "BSCS").Value;
        clearance.EvaluateClearance(hasRequiredCredits: true, hasZeroBalance: true).IsSuccess.Should().BeTrue();
        clearance.ClearanceStatus.Should().Be("Cleared_For_Graduation");
        clearance.ComputeLatinHonors(1.18m).IsSuccess.Should().BeTrue();
        clearance.LatinHonors.Should().Be("Summa Cum Laude");
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_ProbationAndDismissedStandings_BlockGraduationClearance()
    {
        var dbId = Guid.NewGuid().ToString();
        var studentInfoDb = new StudentInformationDbContext(new DbContextOptionsBuilder<StudentInformationDbContext>()
            .UseInMemoryDatabase($"StudentInfo_StandingReg_{dbId}").Options);
        var recordRepo = new StudentAcademicRecordRepository(studentInfoDb);
        var consumer = new GradesPostedIntegrationEventConsumer(
            recordRepo, NullLogger<GradesPostedIntegrationEventConsumer>.Instance);

        var probationRecord = new StudentAcademicRecord(Guid.NewGuid(), "STU-PROB-1");
        probationRecord.AddCourseRecord("SEC-1", "CS-101", 120);
        await recordRepo.AddAsync(probationRecord);

        await consumer.Handle(new GradesPostedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, "SEC-1",
            new Dictionary<string, decimal> { ["STU-PROB-1"] = 1.50m }), CancellationToken.None);

        var reloaded = await recordRepo.GetByStudentIdAsync("STU-PROB-1");
        reloaded!.AcademicStanding.Should().Be("PROBATION");
        var gradResult = reloaded.RequestGraduationClearance(120);
        gradResult.IsFailure.Should().BeTrue();
        gradResult.Error.Code.Should().Be("Graduation.NotGoodStanding");
    }
}
