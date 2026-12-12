namespace Examination.Tests.Regression;

using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Academic;
using Examination.Application.Abstractions;
using Examination.Application.Features.SubmitGrades;
using FluentAssertions;
using MediatR;
using NSubstitute;
using Xunit;

[Trait("Category", "Regression")]
public sealed class SubmitGradesCommandHandlerRegressionTests
{
    [Fact]
    public async Task Handle_PersistsJsonDraftGrades_AndPublishesGradesPostedIntegrationEvent()
    {
        var repo = Substitute.For<IExaminationRepository>();
        var publisher = Substitute.For<IPublisher>();
        var handler = new SubmitGradesCommandHandler(repo, publisher);

        using var doc = JsonDocument.Parse("""
            {
              "STU-2026-001": { "prelim": "3.50", "midterm": 3.75, "final": "3.85" },
              "STU-2026-002": { "prelim": 2.50, "midterm": 2.75, "final": 3.00 }
            }
            """);

        var result = await handler.Handle(new SubmitGradesCommand("SEC-CS101-A", doc.RootElement.Clone()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await repo.Received(1).UpsertGradebookAsync(
            "SEC-CS101-A",
            Arg.Is<IReadOnlyDictionary<string, GradeSubmissionEntry>>(d =>
                d.Count == 2 && d["STU-2026-001"].Final == 3.85m && d["STU-2026-002"].Final == 3.00m),
            Arg.Any<CancellationToken>());

        await publisher.Received(1).Publish(
            Arg.Is<GradesPostedIntegrationEvent>(e =>
                e.SectionId == "SEC-CS101-A" &&
                e.StudentFinalGrades["STU-2026-001"] == 3.85m &&
                e.StudentFinalGrades["STU-2026-002"] == 3.00m),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RejectsEmptyPayload_AndOutOfRangeGrades_WithoutPersistingOrPublishing()
    {
        var repo = Substitute.For<IExaminationRepository>();
        var publisher = Substitute.For<IPublisher>();
        var handler = new SubmitGradesCommandHandler(repo, publisher);

        using var emptyDoc = JsonDocument.Parse("""{ "payload": {} }""");
        var emptyResult = await handler.Handle(new SubmitGradesCommand("SEC-CS101-A", emptyDoc.RootElement.Clone()), CancellationToken.None);
        emptyResult.IsFailure.Should().BeTrue();
        emptyResult.Error.Code.Should().Be("Examination.EmptyGrades");

        using var invalidDoc = JsonDocument.Parse("""{ "STU-1": { "final": -5 } }""");
        var invalidResult = await handler.Handle(new SubmitGradesCommand("SEC-CS101-A", invalidDoc.RootElement.Clone()), CancellationToken.None);
        invalidResult.IsFailure.Should().BeTrue();
        invalidResult.Error.Code.Should().Be("Examination.InvalidGrade");

        await repo.DidNotReceiveWithAnyArgs().UpsertGradebookAsync(default!, default!, default);
        await publisher.DidNotReceiveWithAnyArgs().Publish(Arg.Any<GradesPostedIntegrationEvent>(), default);
    }
}
