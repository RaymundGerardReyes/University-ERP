namespace Payroll.Tests.Regression;

using System;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Administration;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Payroll.Application.Features.GeneratePayslip;
using Payroll.Application.Features.GetPayslips;
using Payroll.Infrastructure.Persistence;
using Payroll.Infrastructure.Repositories;
using Xunit;

[Trait("Category", "Regression")]
public sealed class PayrollPersistenceRegressionTests
{
    [Fact]
    public async Task GeneratePayslip_PersistsPublishesEvent_AndGetPayslipsFiltersByPayPeriod()
    {
        var options = new DbContextOptionsBuilder<PayrollDbContext>()
            .UseInMemoryDatabase($"Payroll_WaveE1_{Guid.NewGuid()}")
            .Options;

        await using var db = new PayrollDbContext(options);
        var repo = new PayslipRepository(db);
        var publisher = Substitute.For<IPublisher>();
        var generateHandler = new GeneratePayslipCommandHandler(repo, publisher);
        var getHandler = new GetPayslipsQueryHandler(repo);

        var invalid = await generateHandler.Handle(
            new GeneratePayslipCommand(Guid.NewGuid(), 0m, 500m, 100m, "Aug 2026"),
            CancellationToken.None);
        invalid.IsFailure.Should().BeTrue();
        invalid.Error.Code.Should().Be("Payroll.InvalidSalary");
        (await db.Payslips.CountAsync()).Should().Be(0);

        var empId = Guid.NewGuid();
        var aug = await generateHandler.Handle(
            new GeneratePayslipCommand(empId, 7500m, 800m, 1200m, "Aug 2026"),
            CancellationToken.None);
        aug.IsSuccess.Should().BeTrue();

        var sep = await generateHandler.Handle(
            new GeneratePayslipCommand(empId, 7500m, 500m, 1000m, "Sep 2026"),
            CancellationToken.None);
        sep.IsSuccess.Should().BeTrue();

        await publisher.Received(1).Publish(
            Arg.Is<PayrollCalculatedIntegrationEvent>(e =>
                e.PayrollBatchId == aug.Value
                && e.TotalDisbursementAmount == 7100m
                && e.PayPeriod == "Aug 2026"),
            Arg.Any<CancellationToken>());

        var augOnly = await getHandler.Handle(new GetPayslipsQuery("Aug 2026"), CancellationToken.None);
        augOnly.Should().ContainSingle(r => r.Id == aug.Value.ToString() && r.NetPay == 7100m);

        var all = await getHandler.Handle(new GetPayslipsQuery(), CancellationToken.None);
        all.Should().HaveCount(2);
    }
}
