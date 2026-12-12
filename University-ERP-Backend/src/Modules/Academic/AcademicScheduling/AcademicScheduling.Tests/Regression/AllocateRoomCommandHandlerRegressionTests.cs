namespace AcademicScheduling.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using AcademicScheduling.Application.Abstractions;
using AcademicScheduling.Application.Features.AllocateRoom;
using AcademicScheduling.Domain.Aggregates;
using FluentAssertions;
using NSubstitute;
using Xunit;

[Trait("Category", "Regression")]
public sealed class AllocateRoomCommandHandlerRegressionTests
{
    [Fact]
    public async Task Handle_RejectsInvalidTimeWindow_AndRoomConflicts_BeforePersisting()
    {
        var repo = Substitute.For<IAcademicSchedulingRepository>();
        var handler = new AllocateRoomCommandHandler(repo);

        var invalidTime = await handler.Handle(
            new AllocateRoomCommand("RM-101", "CS-101", "Monday", TimeSpan.FromHours(11), TimeSpan.FromHours(9), 40),
            CancellationToken.None);
        invalidTime.IsFailure.Should().BeTrue();
        invalidTime.Error.Code.Should().Be("Scheduling.InvalidTime");

        repo.HasRoomConflictAsync("RM-101", "Monday", TimeSpan.FromHours(9), TimeSpan.FromHours(10), Arg.Any<CancellationToken>())
            .Returns(true);

        var conflict = await handler.Handle(
            new AllocateRoomCommand("RM-101", "CS-101", "Monday", TimeSpan.FromHours(9), TimeSpan.FromHours(10), 40),
            CancellationToken.None);
        conflict.IsFailure.Should().BeTrue();
        conflict.Error.Code.Should().Be("Scheduling.Conflict");

        await repo.DidNotReceiveWithAnyArgs().AddRoomAllocationAsync(default!, default);
    }
}
