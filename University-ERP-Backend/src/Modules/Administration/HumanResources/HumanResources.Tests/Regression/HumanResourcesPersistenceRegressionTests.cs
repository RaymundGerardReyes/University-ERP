namespace HumanResources.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using HumanResources.Application.Features.GetEmployees;
using HumanResources.Application.Features.OnboardEmployee;
using HumanResources.Infrastructure.Persistence;
using HumanResources.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

[Trait("Category", "Regression")]
public sealed class HumanResourcesPersistenceRegressionTests
{
    [Fact]
    public async Task OnboardEmployee_ValidatesAndPersists_AndGetEmployeesReturnsLiveRecord()
    {
        var options = new DbContextOptionsBuilder<HumanResourcesDbContext>()
            .UseInMemoryDatabase($"HR_WaveE1_{Guid.NewGuid()}")
            .Options;

        await using var db = new HumanResourcesDbContext(options);
        var repo = new EmployeeRepository(db);
        var onboardHandler = new OnboardEmployeeCommandHandler(repo);
        var getHandler = new GetEmployeesQueryHandler(repo);

        var invalid = await onboardHandler.Handle(
            new OnboardEmployeeCommand("", "Turing", "Professor", "CS"),
            CancellationToken.None);
        invalid.IsFailure.Should().BeTrue();
        invalid.Error.Code.Should().Be("HR.InvalidName");
        (await db.Employees.CountAsync()).Should().Be(0);

        var valid = await onboardHandler.Handle(
            new OnboardEmployeeCommand("Alan", "Turing", "Professor", "CS"),
            CancellationToken.None);
        valid.IsSuccess.Should().BeTrue();

        var employees = await getHandler.Handle(new GetEmployeesQuery(), CancellationToken.None);
        employees.Should().ContainSingle(e =>
            e.Id == valid.Value
            && e.FirstName == "Alan"
            && e.LastName == "Turing"
            && e.Status == "Active");
    }
}
