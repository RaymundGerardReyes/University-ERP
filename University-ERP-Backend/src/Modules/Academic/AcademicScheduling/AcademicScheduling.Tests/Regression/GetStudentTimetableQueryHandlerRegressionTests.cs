namespace AcademicScheduling.Tests.Regression;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AcademicScheduling.Application.Abstractions;
using AcademicScheduling.Application.Features.GetStudentTimetable;
using AcademicScheduling.Domain.Aggregates;
using FluentAssertions;
using NSubstitute;
using Xunit;

[Trait("Category", "Regression")]
public sealed class GetStudentTimetableQueryHandlerRegressionTests
{
    [Fact]
    public async Task Handle_ParsesDayStartAndEndTimeFromSchedule_InsteadOfHardcodingMonday()
    {
        var repo = Substitute.For<IAcademicSchedulingRepository>();
        var facultyId = Guid.NewGuid();
        repo.GetStudentTimetableAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new List<CourseSection>
            {
                new()
                {
                    Id = "SEC-1",
                    CourseCode = "CS-301",
                    Room = "LAB-204",
                    FacultyId = facultyId,
                    Schedule = "TTH 13:30-15:00"
                }
            });

        var handler = new GetStudentTimetableQueryHandler(repo);
        var entries = await handler.Handle(new GetStudentTimetableQuery(Guid.NewGuid(), "2026-1"), CancellationToken.None);

        entries.Should().ContainSingle();
        entries[0].DayOfWeek.Should().Be("TTH");
        entries[0].StartTime.Should().Be("13:30");
        entries[0].EndTime.Should().Be("15:00");
        entries[0].Room.Should().Be("LAB-204");
    }
}
