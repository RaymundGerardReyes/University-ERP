namespace Registrar.Tests.Regression;

using System;
using FluentAssertions;
using Registrar.Domain.Aggregates;
using Xunit;

[Trait("Category", "Regression")]
public class CourseRegistrationRegressionTests
{
    [Fact]
    public void Register_RejectsBlankCourseCode_AndValidateCannotRunTwiceOrAfterDrop()
    {
        CourseRegistration.Register(Guid.NewGuid(), "", "2026-1").Error.Code.Should().Be("Registrar.InvalidCourse");

        var reg = CourseRegistration.Register(Guid.NewGuid(), "CS-101", "2026-1").Value;
        reg.Validate().IsSuccess.Should().BeTrue();
        reg.Validate().Error.Code.Should().Be("Registrar.ValidationFailed");

        var dropped = CourseRegistration.Register(Guid.NewGuid(), "CS-102", "2026-1").Value;
        dropped.DropCourse();
        dropped.Validate().Error.Code.Should().Be("Registrar.ValidationFailed");
    }
}
