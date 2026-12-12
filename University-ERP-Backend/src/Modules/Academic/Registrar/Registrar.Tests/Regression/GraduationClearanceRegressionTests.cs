namespace Registrar.Tests.Regression;

using System;
using FluentAssertions;
using Registrar.Domain.Aggregates;
using Xunit;

[Trait("Category", "Regression")]
public class GraduationClearanceRegressionTests
{
    [Theory]
    [InlineData(1.20, "Summa Cum Laude")]
    [InlineData(1.45, "Magna Cum Laude")]
    [InlineData(1.75, "Cum Laude")]
    [InlineData(1.76, "None")]
    public void ComputeLatinHonors_RespectsExactGpaCutoffs(decimal gpa, string expectedHonor)
    {
        var clearance = GraduationClearance.Initiate(Guid.NewGuid(), "BSCS").Value;
        clearance.EvaluateClearance(true, true).IsSuccess.Should().BeTrue();

        clearance.ComputeLatinHonors(gpa).IsSuccess.Should().BeTrue();
        clearance.LatinHonors.Should().Be(expectedHonor);
    }

    [Fact]
    public void UnclearedOrDeficientCandidate_CannotReceiveLatinHonors()
    {
        var clearance = GraduationClearance.Initiate(Guid.NewGuid(), "BSCS").Value;
        clearance.ComputeLatinHonors(1.10m).Error.Code.Should().Be("Registrar.NotCleared");

        clearance.EvaluateClearance(true, false).Error.Code.Should().Be("Registrar.ClearanceFailed");
        clearance.ClearanceStatus.Should().Be("Deficient");
        clearance.ComputeLatinHonors(1.10m).Error.Code.Should().Be("Registrar.NotCleared");
    }
}
