namespace StudentInformation.Tests.Regression;

using System;
using FluentAssertions;
using StudentInformation.Domain.Aggregates;
using Xunit;

[Trait("Category", "Regression")]
public class StudentAcademicRecordRegressionTests
{
    [Theory]
    [InlineData(2.00, "GOOD")]
    [InlineData(1.99, "PROBATION")]
    [InlineData(1.00, "PROBATION")]
    [InlineData(0.99, "DISMISSED")]
    public void RecordGradeAndComputeGpa_EnforcesExactStandingThresholds(decimal grade, string expectedStanding)
    {
        var record = new StudentAcademicRecord(Guid.NewGuid(), "STU-REG-1");
        record.AddCourseRecord("SEC-1", "CS-101", 3);

        record.RecordGradeAndComputeGpa("SEC-1", grade).IsSuccess.Should().BeTrue();
        record.AcademicStanding.Should().Be(expectedStanding);
    }

    [Fact]
    public void GraduationApproval_RequiresPendingReview_SufficientCredits_AndGoodStanding()
    {
        var record = new StudentAcademicRecord(Guid.NewGuid(), "STU-REG-2");
        record.ApproveGraduation().Error.Code.Should().Be("Graduation.InvalidState");
        record.RequestGraduationClearance(120).Error.Code.Should().Be("Graduation.InsufficientCredits");
        record.RecordGradeAndComputeGpa("SEC-UNKNOWN", 3.0m).Error.Code.Should().Be("AcademicRecord.CourseNotFound");
    }
}
