namespace Payroll.Tests.Regression;

using System;
using FluentAssertions;
using Payroll.Domain.Aggregates;
using Xunit;

[Trait("Category", "Regression")]
public class PayslipRegressionTests
{
    [Fact]
    public void Generate_RejectsNonPositiveBasicSalary_AndBlankPayPeriod()
    {
        Payslip.Generate(Guid.NewGuid(), 0m, 500m, 100m, "2026-12").Error.Code.Should().Be("Payroll.InvalidSalary");
        Payslip.Generate(Guid.NewGuid(), 25000m, 500m, 100m, " ").Error.Code.Should().Be("Payroll.InvalidPeriod");
    }

    [Fact]
    public void Generate_ComputesExactNetPayFormula()
    {
        var payslip = Payslip.Generate(Guid.NewGuid(), 50000.50m, 4500.25m, 6120.75m, "2026-12").Value;
        payslip.NetPay.Should().Be(48380.00m);
    }
}
