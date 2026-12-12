namespace StudentInformation.Tests.Regression;

using System;
using FluentAssertions;
using StudentInformation.Domain.Aggregates;
using StudentInformation.Domain.ValueObjects;
using Xunit;

[Trait("Category", "Regression")]
public class StudentRegressionTests
{
    [Fact]
    public void Enroll_RejectsEmptyEnrollmentNumber_AndEmptyIdentityId()
    {
        Student.Enroll(StudentId.CreateUnique(), Guid.NewGuid(), " ", DateTime.UtcNow).Error.Code.Should().Be("Student.InvalidEnrollmentNumber");
        Student.Enroll(StudentId.CreateUnique(), Guid.Empty, "ENR-001", DateTime.UtcNow).Error.Code.Should().Be("Student.MissingIdentity");
    }

    [Fact]
    public void UpdateContactInformation_RejectsBlankPrimaryPhone_AndPreservesExistingPhone()
    {
        var student = Student.Enroll(StudentId.CreateUnique(), Guid.NewGuid(), "ENR-002", DateTime.UtcNow).Value;
        student.UpdateContactInformation("+639171234567", "Guardian", "+639179999999").IsSuccess.Should().BeTrue();

        var fail = student.UpdateContactInformation("  ", "Other", "+639170000000");
        fail.IsFailure.Should().BeTrue();
        fail.Error.Code.Should().Be("Student.InvalidContact");
        student.PhoneNumber.Should().Be("+639171234567");
    }
}
