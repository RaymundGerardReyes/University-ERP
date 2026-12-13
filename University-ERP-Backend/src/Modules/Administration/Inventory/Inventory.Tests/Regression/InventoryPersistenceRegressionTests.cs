namespace Inventory.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Inventory.Application.Features.AdjustStock;
using Inventory.Application.Features.CreateStockItem;
using Inventory.Application.Features.GetStockItems;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class InventoryPersistenceRegressionTests
{
    [Fact]
    public async Task InventoryStock_CreateAdjustRejectNegative_AndFlagLowStock()
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase($"Inventory_WaveE2_{Guid.NewGuid()}")
            .Options;

        await using var db = new InventoryDbContext(options);
        var repo = new StockItemRepository(db);
        var createHandler = new CreateStockItemCommandHandler(repo);
        var adjustHandler = new AdjustStockCommandHandler(repo);
        var getHandler = new GetStockItemsQueryHandler(repo);

        var created = await createHandler.Handle(
            new CreateStockItemCommand("Lab Gloves", "Consumables", 15, 10, "Science Storage A"),
            CancellationToken.None);
        created.IsSuccess.Should().BeTrue();

        var tooLow = await adjustHandler.Handle(
            new AdjustStockCommand(created.Value, -20, "Over-issuance"),
            CancellationToken.None);
        tooLow.IsFailure.Should().BeTrue();
        tooLow.Error.Code.Should().Be("Inventory.InsufficientStock");

        var adjusted = await adjustHandler.Handle(
            new AdjustStockCommand(created.Value, -6, "Lab distribution"),
            CancellationToken.None);
        adjusted.IsSuccess.Should().BeTrue();
        adjusted.Value.NewQuantity.Should().Be(9);
        adjusted.Value.Status.Should().Be("LowStock");

        var items = await getHandler.Handle(new GetStockItemsQuery(), CancellationToken.None);
        items.Should().ContainSingle(i => i.Id == created.Value && i.Quantity == 9 && i.IsLowStock);
    }
}
