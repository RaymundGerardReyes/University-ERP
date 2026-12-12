namespace StudentInformation.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StudentInformation.Application.Features.UpdateContactInfo;
using StudentInformation.Domain.Aggregates;
using StudentInformation.Domain.ValueObjects;
using StudentInformation.Infrastructure.Persistence;
using StudentInformation.Infrastructure.Repositories;
using Xunit;

[Trait("Category", "Regression")]
public sealed class UpdateContactInfoCommandHandlerRegressionTests
{
    [Fact]
    public async Task Handle_UpdatesExistingStudentWithoutDuplicateInsertCrash()
    {
        var options = new DbContextOptionsBuilder<StudentInformationDbContext>()
            .UseInMemoryDatabase($"StudentInfo_UpdateContact_{Guid.NewGuid()}")
            .Options;

        await using var db = new StudentInformationDbContext(options);
        var repo = new StudentRepository(db);

        var studentId = StudentId.CreateUnique();
        var student = Student.Enroll(studentId, Guid.NewGuid(), "ENR-REG-UPD-01", DateTime.UtcNow).Value;
        await repo.AddAsync(student);

        var handler = new UpdateContactInfoCommandHandler(repo);
        var result = await handler.Handle(
            new UpdateContactInfoCommand(studentId.Value, "+639171112222", "Maria Cruz", "+639173334444"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var reloaded = await repo.GetByIdAsync(studentId);
        reloaded!.PhoneNumber.Should().Be("+639171112222");
        reloaded.EmergencyContactName.Should().Be("Maria Cruz");
        reloaded.EmergencyContactNumber.Should().Be("+639173334444");
    }

    [Fact]
    public async Task Handle_WhenStudentDoesNotExist_ReturnsStudentNotFound()
    {
        var options = new DbContextOptionsBuilder<StudentInformationDbContext>()
            .UseInMemoryDatabase($"StudentInfo_UpdateMissing_{Guid.NewGuid()}")
            .Options;

        await using var db = new StudentInformationDbContext(options);
        var handler = new UpdateContactInfoCommandHandler(new StudentRepository(db));

        var result = await handler.Handle(
            new UpdateContactInfoCommand(Guid.NewGuid(), "+639171112222", "Guard", "+639170000000"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Student.NotFound");
    }
}
