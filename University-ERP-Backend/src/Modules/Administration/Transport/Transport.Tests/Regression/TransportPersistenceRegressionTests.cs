namespace Transport.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Transport.Application.Features.AssignRoute;
using Transport.Application.Features.CreateBusRoute;
using Transport.Application.Features.GetFleetStatus;
using Transport.Infrastructure.Persistence;
using Transport.Infrastructure.Repositories;
using Xunit;

[Trait("Category", "Regression")]
public sealed class TransportPersistenceRegressionTests
{
    [Fact]
    public async Task Transport_CreateRouteAssignDriver_AndGetFleetStatusReflectsCounts()
    {
        var options = new DbContextOptionsBuilder<TransportDbContext>()
            .UseInMemoryDatabase($"Transport_WaveE2_{Guid.NewGuid()}")
            .Options;

        await using var db = new TransportDbContext(options);
        var repo = new BusRouteRepository(db);
        var createHandler = new CreateBusRouteCommandHandler(repo);
        var assignHandler = new AssignRouteCommandHandler(repo);
        var statusHandler = new GetFleetStatusQueryHandler(repo);

        var created = await createHandler.Handle(
            new CreateBusRouteCommand("North Campus Loop", "ABC-1234", 45),
            CancellationToken.None);
        created.IsSuccess.Should().BeTrue();

        var before = await statusHandler.Handle(new GetFleetStatusQuery(), CancellationToken.None);
        before.TotalRoutes.Should().Be(1);
        before.ActiveRoutes.Should().Be(0);
        before.UnassignedRoutes.Should().Be(1);

        var notFound = await assignHandler.Handle(new AssignRouteCommand(Guid.NewGuid(), "DRV-802"), CancellationToken.None);
        notFound.IsFailure.Should().BeTrue();
        notFound.Error.Code.Should().Be("Transport.NotFound");

        var assigned = await assignHandler.Handle(new AssignRouteCommand(created.Value, "DRV-802"), CancellationToken.None);
        assigned.IsSuccess.Should().BeTrue();

        var after = await statusHandler.Handle(new GetFleetStatusQuery(), CancellationToken.None);
        after.TotalRoutes.Should().Be(1);
        after.ActiveRoutes.Should().Be(1);
        after.UnassignedRoutes.Should().Be(0);
        after.Routes.Should().ContainSingle(r => r.Id == created.Value && r.DriverId == "DRV-802" && r.Status == "Active");
    }
}
