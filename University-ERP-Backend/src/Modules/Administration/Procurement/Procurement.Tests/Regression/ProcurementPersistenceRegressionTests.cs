namespace Procurement.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Procurement.Application.Features.CreatePurchaseOrder;
using Procurement.Application.Features.GetPurchaseOrders;
using Procurement.Infrastructure.Persistence;
using Procurement.Infrastructure.Repositories;
using Xunit;

[Trait("Category", "Regression")]
public sealed class ProcurementPersistenceRegressionTests
{
    [Fact]
    public async Task CreatePurchaseOrder_ValidatesAndPersists_AndGetOrdersReturnsLiveRecord()
    {
        var options = new DbContextOptionsBuilder<ProcurementDbContext>()
            .UseInMemoryDatabase($"Procurement_WaveE2_{Guid.NewGuid()}")
            .Options;

        await using var db = new ProcurementDbContext(options);
        var repo = new PurchaseOrderRepository(db);
        var createHandler = new CreatePurchaseOrderCommandHandler(repo);
        var getHandler = new GetPurchaseOrdersQueryHandler(repo);

        var badVendor = await createHandler.Handle(new CreatePurchaseOrderCommand("", 5000m), CancellationToken.None);
        badVendor.IsFailure.Should().BeTrue();
        badVendor.Error.Code.Should().Be("Procurement.InvalidVendor");

        var badAmount = await createHandler.Handle(new CreatePurchaseOrderCommand("VND-001", 0m), CancellationToken.None);
        badAmount.IsFailure.Should().BeTrue();
        badAmount.Error.Code.Should().Be("Procurement.InvalidAmount");

        var valid = await createHandler.Handle(new CreatePurchaseOrderCommand("VND-001", 42500m), CancellationToken.None);
        valid.IsSuccess.Should().BeTrue();

        var orders = await getHandler.Handle(new GetPurchaseOrdersQuery(), CancellationToken.None);
        orders.Should().ContainSingle(o =>
            o.Id == valid.Value
            && o.VendorId == "VND-001"
            && o.TotalAmount == 42500m
            && o.Status == "PendingApproval");
    }
}
