namespace Facilities.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using Facilities.Application.Features.BookFacility;
using Facilities.Application.Features.GetReservations;
using Facilities.Infrastructure.Persistence;
using Facilities.Infrastructure.Repositories;
using Facilities.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class FacilitiesPersistenceRegressionTests
{
    [Fact]
    public async Task BookFacility_EnforcesConflictsAndAvailabilityApi_AndPersistsReservations()
    {
        var options = new DbContextOptionsBuilder<FacilitiesDbContext>()
            .UseInMemoryDatabase($"Facilities_WaveE1_{Guid.NewGuid()}")
            .Options;

        await using var db = new FacilitiesDbContext(options);
        var repo = new FacilityReservationRepository(db);
        var bookHandler = new BookFacilityCommandHandler(repo);
        var getHandler = new GetFacilityReservationsQueryHandler(repo);
        var availabilityApi = new FacilitiesSpaceAvailabilityApiAdapter(repo);

        var start = new DateTime(2026, 9, 15, 9, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 9, 15, 11, 0, 0, DateTimeKind.Utc);

        // Invalid time range rejected
        var invalidTime = await bookHandler.Handle(
            new BookFacilityCommand(null, end, start, "Room 101", "Dr. Jenkins"),
            CancellationToken.None);
        invalidTime.IsFailure.Should().BeTrue();
        invalidTime.Error.Code.Should().Be("Facilities.InvalidTime");

        // Valid booking using frontend RoomName/ReservedBy fields persists
        var first = await bookHandler.Handle(
            new BookFacilityCommand(null, start, end, "Room 101", "Dr. Jenkins"),
            CancellationToken.None);
        first.IsSuccess.Should().BeTrue();

        // Overlapping booking rejected
        var overlap = await bookHandler.Handle(
            new BookFacilityCommand("Room 101", start.AddMinutes(30), end.AddMinutes(30)),
            CancellationToken.None);
        overlap.IsFailure.Should().BeTrue();
        overlap.Error.Code.Should().Be("Facilities.RoomConflict");

        // IFacilitiesSpaceAvailabilityApi reflects live conflict state
        (await availabilityApi.IsRoomAvailableAsync("Room 101", start.AddMinutes(15), end.AddMinutes(-15))).Should().BeFalse();
        (await availabilityApi.IsRoomAvailableAsync("Room 101", end, end.AddHours(2))).Should().BeTrue();

        var availableRooms = await availabilityApi.GetAvailableRoomsAsync(40, start, end);
        availableRooms.Should().NotContain(r => r.RoomName == "Room 101");
        availableRooms.Should().Contain(r => r.RoomName == "Room 102");

        var persisted = await getHandler.Handle(new GetFacilityReservationsQuery(), CancellationToken.None);
        persisted.Should().ContainSingle(r => r.Id == first.Value && r.RoomName == "Room 101" && r.ReservedBy == "Dr. Jenkins");
    }
}
