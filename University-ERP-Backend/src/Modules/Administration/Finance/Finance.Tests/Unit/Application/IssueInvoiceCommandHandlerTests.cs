namespace Finance.Tests.Unit.Application;

using System;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Administration;
using Finance.Application.Abstractions;
using Finance.Application.Features.IssueInvoice;
using Finance.Domain.Aggregates;
using FluentAssertions;
using MediatR;
using Moq;
using Xunit;

public class IssueInvoiceCommandHandlerTests
{
    private readonly Mock<IStudentBillingRepository> _repositoryMock;
    private readonly Mock<IPublisher> _publisherMock;
    private readonly IssueInvoiceCommandHandler _handler;

    public IssueInvoiceCommandHandlerTests()
    {
        _repositoryMock = new Mock<IStudentBillingRepository>();
        _publisherMock = new Mock<IPublisher>();
        _handler = new IssueInvoiceCommandHandler(_repositoryMock.Object, _publisherMock.Object);
    }

    [Fact]
    public async Task IssueInvoice_Should_Return_Success_And_Call_Repository_AddAsync_When_Valid()
    {
        var command = new IssueInvoiceCommand(Guid.NewGuid(), 1500m, "Fall Semester Tuition");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<StudentBilling>(), It.IsAny<CancellationToken>()), Times.Once);
        _publisherMock.Verify(
            p => p.Publish(
                It.Is<InvoiceIssuedIntegrationEvent>(e =>
                    e.InvoiceId == result.Value &&
                    e.StudentId == command.StudentId &&
                    e.Amount == 1500m &&
                    e.Description == "Fall Semester Tuition"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task IssueInvoice_Should_Persist_Before_Publishing_IntegrationEvent()
    {
        var callSequence = new System.Collections.Generic.List<string>();
        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<StudentBilling>(), It.IsAny<CancellationToken>()))
            .Callback(() => callSequence.Add("AddAsync"))
            .Returns(Task.CompletedTask);
        _publisherMock
            .Setup(p => p.Publish<InvoiceIssuedIntegrationEvent>(It.IsAny<InvoiceIssuedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<InvoiceIssuedIntegrationEvent, CancellationToken>((_, _) => callSequence.Add("Publish"))
            .Returns(Task.CompletedTask);

        var command = new IssueInvoiceCommand(
            Guid.NewGuid(),
            2200m,
            "Lab Fee",
            "TERM-SPRING-2027",
            new DateTime(2027, 2, 15, 0, 0, 0, DateTimeKind.Utc));

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        callSequence.Should().ContainInOrder("AddAsync", "Publish");
    }

    [Fact]
    public async Task IssueInvoice_Should_Return_Failure_And_NotPublish_When_Domain_Validation_Fails()
    {
        // Negative amount violates the domain invariant
        var command = new IssueInvoiceCommand(Guid.NewGuid(), -500m, "Invalid Invoice");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Finance.InvalidAmount");
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<StudentBilling>(), It.IsAny<CancellationToken>()), Times.Never);
        _publisherMock.Verify(p => p.Publish(It.IsAny<InvoiceIssuedIntegrationEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task IssueInvoice_Should_Support_Legacy_SingleArg_Handler_Constructor_Without_Publisher()
    {
        var legacyHandler = new IssueInvoiceCommandHandler(_repositoryMock.Object);
        var command = new IssueInvoiceCommand(Guid.NewGuid(), 950m, "Legacy Caller Tuition");

        var result = await legacyHandler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<StudentBilling>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
