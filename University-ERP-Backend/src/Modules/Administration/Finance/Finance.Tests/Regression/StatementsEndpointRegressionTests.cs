namespace Finance.Tests.Regression;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Finance.Application.Abstractions;
using Finance.Domain.Aggregates;
using Finance.Presentation.Endpoints;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

[Trait("Category", "Regression")]
public sealed class StatementsEndpointRegressionTests
{
    [Fact]
    public async Task GetStatementDetail_WhenStudentHasNoBilling_Returns404AndNeverLeaksOtherStudentsStatement()
    {
        var otherStudentBilling = StudentBilling.IssueInvoice(Guid.NewGuid(), 42000m, "BSCS Private Ledger").Value;
        var requestedStudentId = Guid.NewGuid();

        var repoMock = new Mock<IStudentBillingRepository>();
        repoMock.Setup(r => r.GetByStudentIdAsync(requestedStudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentBilling?)null);
        repoMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<StudentBilling> { otherStudentBilling });

        var endpoint = new StatementsEndpoint(repoMock.Object);

        var result = await endpoint.GetStatementDetail(requestedStudentId.ToString(), CancellationToken.None);

        result.Should().BeOfType<NotFoundObjectResult>();
        repoMock.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetStatementDetail_AndPostAdjustment_RejectInvalidStudentIdAndNonPositiveAmount()
    {
        var repoMock = new Mock<IStudentBillingRepository>();
        var endpoint = new StatementsEndpoint(repoMock.Object);

        (await endpoint.GetStatementDetail("not-a-guid", CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();
        (await endpoint.PostAdjustment("not-a-guid", new PostAdjustmentRequest(100m, "Fee", "DEBIT"), CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();
        (await endpoint.PostAdjustment(Guid.NewGuid().ToString(), new PostAdjustmentRequest(0m, "Fee", "DEBIT"), CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();
    }
}
