namespace AssetManagement.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using AssetManagement.Application.Features.GetAssets;
using AssetManagement.Application.Features.RegisterAsset;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class AssetManagementPersistenceRegressionTests
{
    [Fact]
    public async Task RegisterAsset_ValidatesAndPersists_AndGetAssetsReturnsLiveRecord()
    {
        var options = new DbContextOptionsBuilder<AssetManagementDbContext>()
            .UseInMemoryDatabase($"Assets_WaveE2_{Guid.NewGuid()}")
            .Options;

        await using var db = new AssetManagementDbContext(options);
        var repo = new AssetRepository(db);
        var registerHandler = new RegisterAssetCommandHandler(repo);
        var getHandler = new GetAssetsQueryHandler(repo);

        var invalid = await registerHandler.Handle(
            new RegisterAssetCommand("", "IT Equipment", "SN-001", 2400m),
            CancellationToken.None);
        invalid.IsFailure.Should().BeTrue();
        invalid.Error.Code.Should().Be("AssetManagement.InvalidName");
        (await db.Assets.CountAsync()).Should().Be(0);

        var valid = await registerHandler.Handle(
            new RegisterAssetCommand("MacBook Pro M3", "IT Equipment", "SN-9021", 2400m),
            CancellationToken.None);
        valid.IsSuccess.Should().BeTrue();

        var assets = await getHandler.Handle(new GetAssetsQuery(), CancellationToken.None);
        assets.Should().ContainSingle(a =>
            a.Id == valid.Value
            && a.Name == "MacBook Pro M3"
            && a.SerialNumber == "SN-9021"
            && a.Value == 2400m
            && a.Status == "Active");
    }
}
