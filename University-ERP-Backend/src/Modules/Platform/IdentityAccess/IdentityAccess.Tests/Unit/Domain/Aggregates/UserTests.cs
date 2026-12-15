namespace IdentityAccess.Tests.Unit.Domain.Aggregates;

using FluentAssertions;
using IdentityAccess.Domain.Aggregates;
using Xunit;

public class UserTests
{
    [Fact]
    public void Should_Create_Valid_User_With_Default_Applicant_Role()
    {
        var result = User.Register("test@university.edu", "John", "Doe", "hashed_password_123");

        result.IsSuccess.Should().BeTrue();
        result.Value.Email.Should().Be("test@university.edu");
        result.Value.Role.Should().Be("Applicant");
        result.Value.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Should_Persist_Explicit_Role_When_Provided()
    {
        var result = User.Register("registrar@university.edu", "Reg", "User", "hashed_password_123", "Registrar");

        result.IsSuccess.Should().BeTrue();
        result.Value.Role.Should().Be("Registrar");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Should_Reject_User_Creation_When_Email_Is_Empty(string? invalidEmail)
    {
        var result = User.Register(invalidEmail!, "John", "Doe", "hashed_password_123");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.InvalidEmail");
    }

    [Fact]
    public void Should_Reject_User_Creation_When_PasswordHash_Is_Empty()
    {
        var result = User.Register("test@university.edu", "John", "Doe", "");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.InvalidPassword");
    }

    [Fact]
    public void Should_Deactivate_User_Successfully()
    {
        var user = User.Register("test@university.edu", "John", "Doe", "hash").Value;
        user.Deactivate();
        user.IsActive.Should().BeFalse();
    }
}
