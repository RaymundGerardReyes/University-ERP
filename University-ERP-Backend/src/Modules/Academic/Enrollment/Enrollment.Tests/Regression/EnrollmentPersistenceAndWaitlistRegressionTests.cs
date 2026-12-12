namespace Enrollment.Tests.Regression;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enrollment.Application.Features.AddCourse;
using Enrollment.Application.Features.DropCourse;
using Enrollment.Application.Features.GetCurrentRegistration;
using Enrollment.Application.Features.Waitlist.JoinWaitlist;
using Enrollment.Application.Features.Waitlist.PromoteWaitlist;
using Enrollment.Domain.Events;
using Enrollment.Infrastructure.Persistence;
using Enrollment.Infrastructure.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class EnrollmentPersistenceAndWaitlistRegressionTests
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
    public async Task AddCourse_DropCourse_AndWaitlistPromotion_PersistAndDispatchDomainEvents()
    {
        var options = new DbContextOptionsBuilder<EnrollmentDbContext>()
            .UseInMemoryDatabase($"Enrollment_WaveC1_{Guid.NewGuid()}")
            .Options;

        await using var db = new EnrollmentDbContext(options);
        var regRepo = new TermRegistrationRepository(db);
        var waitlistRepo = new WaitlistRepository(db);
        var published = new List<object>();
        var publisher = new CapturingPublisher(published);

        var addHandler = new AddCourseCommandHandler(regRepo);
        var dropHandler = new DropCourseCommandHandler(regRepo, publisher);
        var queryHandler = new GetCurrentRegistrationQueryHandler(regRepo);
        var joinHandler = new JoinWaitlistCommandHandler(waitlistRepo);
        var promoteHandler = new PromoteWaitlistCommandHandler(waitlistRepo, regRepo, publisher);

        // 1. Student A adds CS-201; duplicate add must fail
        var add1 = await addHandler.Handle(new AddCourseCommand("STU-A", "SEC-CS201", "2026-1", "CS-201", 3), CancellationToken.None);
        add1.IsSuccess.Should().BeTrue();
        var dupAdd = await addHandler.Handle(new AddCourseCommand("STU-A", "SEC-CS201", "2026-1", "CS-201", 3), CancellationToken.None);
        dupAdd.IsFailure.Should().BeTrue();
        dupAdd.Error.Code.Should().Be("Enrollment.AlreadyEnrolled");

        // 2. Student B joins waitlist for SEC-CS201 (and has an active term registration)
        (await addHandler.Handle(new AddCourseCommand("STU-B", "SEC-MATH101", "2026-1", "MATH-101", 3), CancellationToken.None)).IsSuccess.Should().BeTrue();
        var waitRes = await joinHandler.Handle(new JoinWaitlistCommand("STU-B", "SEC-CS201", "2026-1", "CS-201", 3), CancellationToken.None);
        waitRes.IsSuccess.Should().BeTrue();

        // 3. Student A drops SEC-CS201 -> raises CourseDroppedDomainEvent after persistence
        var currentA = await queryHandler.Handle(new GetCurrentRegistrationQuery("STU-A"), CancellationToken.None);
        currentA.Should().NotBeNull();
        var lineItemId = currentA!.Courses.Single(c => c.SectionId == "SEC-CS201").Id;

        var dropRes = await dropHandler.Handle(new DropCourseCommand("STU-A", lineItemId, "Schedule conflict"), CancellationToken.None);
        dropRes.IsSuccess.Should().BeTrue();
        published.OfType<CourseDroppedDomainEvent>().Should().ContainSingle(e => e.StudentId == "STU-A" && e.SectionId == "SEC-CS201");

        // 4. Promote waitlist -> Student B receives SEC-CS201 + WaitlistPromotedDomainEvent published; duplicate Promote blocked
        var promoRes = await promoteHandler.Handle(new PromoteWaitlistCommand("SEC-CS201", "2026-1"), CancellationToken.None);
        promoRes.IsSuccess.Should().BeTrue();
        published.OfType<WaitlistPromotedDomainEvent>().Should().ContainSingle(e => e.StudentId == "STU-B" && e.CourseCode == "CS-201");

        var currentB = await queryHandler.Handle(new GetCurrentRegistrationQuery("STU-B"), CancellationToken.None);
        currentB!.EnrolledCredits.Should().Be(6);
        currentB.Courses.Should().Contain(c => c.SectionId == "SEC-CS201");

        var promotedEntry = await db.WaitlistEntries.FirstAsync(w => w.Id == waitRes.Value);
        promotedEntry.Promote().Error.Code.Should().Be("Enrollment.WaitlistAlreadyProcessed");
    }
}
