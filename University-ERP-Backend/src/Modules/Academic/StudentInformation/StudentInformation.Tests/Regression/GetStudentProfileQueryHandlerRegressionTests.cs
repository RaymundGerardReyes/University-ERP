namespace StudentInformation.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StudentInformation.Application.Features.GetStudentInformation;
using StudentInformation.Domain.Aggregates;
using StudentInformation.Domain.ValueObjects;
using StudentInformation.Infrastructure.Persistence;
using StudentInformation.Infrastructure.Repositories;
using Xunit;

[Trait("Category", "Regression")]
public sealed class GetStudentProfileQueryHandlerRegressionTests
{
    [Fact]
    public async Task Handle_ReadsPersistedAcademicRecordAndStudentContact_InsteadOfHardcodedAlexMorgan()
    {
        var options = new DbContextOptionsBuilder<StudentInformationDbContext>()
            .UseInMemoryDatabase($"StudentInfo_RealProfile_{Guid.NewGuid()}")
            .Options;

        await using var db = new StudentInformationDbContext(options);
        var studentRepo = new StudentRepository(db);
        var recordRepo = new StudentAcademicRecordRepository(db);

        var studentId = StudentId.CreateUnique();
        var student = Student.Enroll(studentId, Guid.NewGuid(), "STU-2026-5501", new DateTime(2025, 8, 15, 0, 0, 0, DateTimeKind.Utc)).Value;
        student.UpdateContactInformation("+639175551234", "Parent", "+639175559999");
        await studentRepo.AddAsync(student);

        var record = new StudentAcademicRecord(Guid.NewGuid(), "STU-2026-5501");
        record.AddCourseRecord("SEC-CS101-A", "CS-101", 3);
        record.AddCourseRecord("SEC-MATH101-A", "MATH-101", 4);
        record.RecordGradeAndComputeGpa("SEC-CS101-A", 3.50m);
        await recordRepo.AddAsync(record);

        var profileHandler = new GetStudentProfileQueryHandler(recordRepo, studentRepo);
        var profile = await profileHandler.Handle(new GetStudentProfileQuery(studentId.Value.ToString()), CancellationToken.None);

        profile.FirstName.Should().NotBe("Alex");
        profile.LastName.Should().NotBe("Morgan");
        profile.Id.Should().Be("STU-2026-5501");
        profile.Cgpa.Should().Be(3.50);
        profile.TotalCreditsEarned.Should().Be(3);
        profile.EnrollmentYear.Should().Be(2025);
        profile.PhoneNumber.Should().Be("+639175551234");

        var enrollHandler = new GetStudentEnrollmentsQueryHandler(recordRepo, studentRepo);
        var enrollments = await enrollHandler.Handle(new GetStudentEnrollmentsQuery("STU-2026-5501"), CancellationToken.None);

        enrollments.Should().HaveCount(2);
        enrollments.Should().Contain(e => e.CourseCode == "CS-101" && e.Status == "Completed" && e.Grade == "3.50");
        enrollments.Should().Contain(e => e.CourseCode == "MATH-101" && e.Status == "Active" && e.Grade == null);
    }

    [Fact]
    public async Task Handle_WhenStudentNotFound_ReturnsEmptyEnrollmentsList()
    {
        var options = new DbContextOptionsBuilder<StudentInformationDbContext>()
            .UseInMemoryDatabase($"StudentInfo_MissingProfile_{Guid.NewGuid()}")
            .Options;

        await using var db = new StudentInformationDbContext(options);
        var handler = new GetStudentEnrollmentsQueryHandler(new StudentAcademicRecordRepository(db));

        var enrollments = await handler.Handle(new GetStudentEnrollmentsQuery("NON-EXISTENT-ID"), CancellationToken.None);
        enrollments.Should().BeEmpty();
    }
}
