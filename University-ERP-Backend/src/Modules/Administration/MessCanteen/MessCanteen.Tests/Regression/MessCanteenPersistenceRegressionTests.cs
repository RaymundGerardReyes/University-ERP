namespace MessCanteen.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MessCanteen.Application.Features.GetCanteenMetrics;
using MessCanteen.Application.Features.ReserveMeal;
using MessCanteen.Domain.Aggregates;
using MessCanteen.Infrastructure.Persistence;
using MessCanteen.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class MessCanteenPersistenceRegressionTests
{
    [Fact]
    public async Task ReserveMeal_ValidatesAndPersists_AndMetricsReflectActivePlansAndTodayRevenue()
    {
        var options = new DbContextOptionsBuilder<MessCanteenDbContext>()
            .UseInMemoryDatabase($"MessCanteen_WaveE2_{Guid.NewGuid()}")
            .Options;

        await using var db = new MessCanteenDbContext(options);
        var repo = new MessCanteenRepository(db);
        var reserveHandler = new ReserveMealCommandHandler(repo);
        var metricsHandler = new GetCanteenMetricsQueryHandler(repo);

        var plan = MealPlan.Create("Standard Lunch Plan", 150m).Value;
        await repo.AddMealPlanAsync(plan);

        var invalid = await reserveHandler.Handle(
            new ReserveMealCommand(Guid.Empty, plan.Id, DateTime.UtcNow),
            CancellationToken.None);
        invalid.IsFailure.Should().BeTrue();
        invalid.Error.Code.Should().Be("MessCanteen.InvalidStudent");

        var studentId = Guid.NewGuid();
        var valid = await reserveHandler.Handle(
            new ReserveMealCommand(studentId, plan.Id, DateTime.UtcNow),
            CancellationToken.None);
        valid.IsSuccess.Should().BeTrue();

        var metrics = await metricsHandler.Handle(new GetCanteenMetricsQuery(), CancellationToken.None);
        metrics.ActivePlans.Should().Be(1);
        metrics.MealsServedToday.Should().Be(1);
        metrics.RevenueToday.Should().Be(150m);
        metrics.RecentOrders.Should().ContainSingle(o => o.Id == valid.Value && o.StudentId == studentId && o.Status == "Reserved");
    }
}
