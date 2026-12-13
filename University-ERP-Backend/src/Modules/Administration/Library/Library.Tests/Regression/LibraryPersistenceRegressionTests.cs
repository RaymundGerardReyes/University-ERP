namespace Library.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Library.Application.Features.AddCatalogItem;
using Library.Application.Features.CheckoutItem;
using Library.Application.Features.GetCatalog;
using Library.Application.Features.ReturnItem;
using Library.Infrastructure.Persistence;
using Library.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class LibraryPersistenceRegressionTests
{
    [Fact]
    public async Task LibraryCatalog_AddCheckoutRejectDuplicateAndReturn_PersistsLifecycle()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase($"Library_WaveE1_{Guid.NewGuid()}")
            .Options;

        await using var db = new LibraryDbContext(options);
        var repo = new CatalogItemRepository(db);
        var addHandler = new AddCatalogItemCommandHandler(repo);
        var checkoutHandler = new CheckoutItemCommandHandler(repo);
        var returnHandler = new ReturnItemCommandHandler(repo);
        var getHandler = new GetCatalogItemsQueryHandler(repo);

        var added = await addHandler.Handle(
            new AddCatalogItemCommand("Clean Architecture", "Robert C. Martin", "978-0134494166", "Book"),
            CancellationToken.None);
        added.IsSuccess.Should().BeTrue();

        var borrowerId = Guid.NewGuid();
        var checkout = await checkoutHandler.Handle(new CheckoutItemCommand(added.Value, borrowerId), CancellationToken.None);
        checkout.IsSuccess.Should().BeTrue();

        // Duplicate checkout rejected
        var dupCheckout = await checkoutHandler.Handle(new CheckoutItemCommand(added.Value, Guid.NewGuid()), CancellationToken.None);
        dupCheckout.IsFailure.Should().BeTrue();
        dupCheckout.Error.Code.Should().Be("Library.ItemNotAvailable");

        var checkedOutCatalog = await getHandler.Handle(new GetCatalogItemsQuery(), CancellationToken.None);
        checkedOutCatalog.Should().ContainSingle(i => i.Id == added.Value && !i.IsAvailable && i.CurrentBorrowerId == borrowerId);

        // Return restores availability
        var returned = await returnHandler.Handle(new ReturnItemCommand(added.Value), CancellationToken.None);
        returned.IsSuccess.Should().BeTrue();

        var availableCatalog = await getHandler.Handle(new GetCatalogItemsQuery(), CancellationToken.None);
        availableCatalog.Should().ContainSingle(i => i.Id == added.Value && i.IsAvailable && i.CurrentBorrowerId == null);
    }
}
