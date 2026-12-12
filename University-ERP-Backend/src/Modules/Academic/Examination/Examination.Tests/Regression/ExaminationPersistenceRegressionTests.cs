namespace Examination.Tests.Regression;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Academic;
using Examination.Application.Features.CreateQuestion;
using Examination.Application.Features.PublishExamResult;
using Examination.Infrastructure.Persistence;
using Examination.Infrastructure.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class ExaminationPersistenceRegressionTests
{
    private sealed class CapturingPublisher(List<object> events) : IPublisher
    {
        public Task Publish(object notification, CancellationToken cancellationToken = default)
        {
            events.Add(notification);
            return Task.CompletedTask;
        }

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            events.Add(notification!);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CreateQuestion_AndPublishExamResult_PersistToDbAndPublishEvent()
    {
        var options = new DbContextOptionsBuilder<ExaminationDbContext>()
            .UseInMemoryDatabase($"Exam_Wave2A_{Guid.NewGuid()}")
            .Options;

        await using var db = new ExaminationDbContext(options);
        var repo = new ExaminationRepository(db);
        var published = new List<object>();

        var createHandler = new CreateQuestionCommandHandler(repo);
        var qResult = await createHandler.Handle(new CreateQuestionCommand("CS101", "Explain Big-O notation.", "Comprehension"), CancellationToken.None);
        qResult.IsSuccess.Should().BeTrue();
        (await db.QuestionItems.CountAsync()).Should().Be(1);

        var studentId = Guid.NewGuid();
        var assessmentId = Guid.NewGuid();
        var publishHandler = new PublishExamResultCommandHandler(repo, new CapturingPublisher(published));
        var badScore = await publishHandler.Handle(new PublishExamResultCommand(assessmentId, studentId, "CS101", 150m, "A"), CancellationToken.None);
        badScore.IsFailure.Should().BeTrue();
        published.Should().BeEmpty();

        var ok = await publishHandler.Handle(new PublishExamResultCommand(assessmentId, studentId, "CS101", 94.5m, "A"), CancellationToken.None);
        ok.IsSuccess.Should().BeTrue();

        var persisted = await repo.GetExamResultsByStudentAsync(studentId);
        persisted.Should().ContainSingle(r => r.AssessmentId == assessmentId && r.IsPublished && r.Score == 94.5m);
        published.OfType<ExamResultPublishedIntegrationEvent>().Should().ContainSingle(ev => ev.StudentId == studentId && ev.Grade == "A");
    }
}
