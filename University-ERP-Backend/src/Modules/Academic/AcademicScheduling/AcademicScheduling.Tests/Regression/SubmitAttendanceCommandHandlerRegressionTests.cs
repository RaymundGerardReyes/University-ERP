namespace AcademicScheduling.Tests.Regression;

using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AcademicScheduling.Application.Abstractions;
using AcademicScheduling.Application.Features.SubmitAttendance;
using AcademicScheduling.Domain.Aggregates;
using FluentAssertions;
using NSubstitute;
using Xunit;

[Trait("Category", "Regression")]
public sealed class SubmitAttendanceCommandHandlerRegressionTests
{
    [Fact]
    public async Task Handle_SerializesClrDictionaryToValidJsonb_AndRejectsBlankSectionId()
    {
        var repo = Substitute.For<IAcademicSchedulingRepository>();
        AttendanceRecord? captured = null;
        repo.AddAttendanceRecordAsync(Arg.Do<AttendanceRecord>(r => captured = r), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var handler = new SubmitAttendanceCommandHandler(repo);

        var blank = await handler.Handle(new SubmitAttendanceCommand("", new { }), CancellationToken.None);
        blank.IsFailure.Should().BeTrue();
        blank.Error.Code.Should().Be("Scheduling.InvalidSection");

        var payload = new Dictionary<string, string> { ["STU-1"] = "Present" };
        var ok = await handler.Handle(new SubmitAttendanceCommand("SEC-CS101-A", payload), CancellationToken.None);
        ok.IsSuccess.Should().BeTrue();

        captured.Should().NotBeNull();
        using var doc = JsonDocument.Parse(captured!.Data);
        doc.RootElement.GetProperty("STU-1").GetString().Should().Be("Present");
        await repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
