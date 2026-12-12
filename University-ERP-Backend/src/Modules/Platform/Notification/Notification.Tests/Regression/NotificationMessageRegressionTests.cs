namespace Notification.Tests.Regression;

using FluentAssertions;
using Notification.Domain.Aggregates;
using Xunit;

[Trait("Category", "Regression")]
public class NotificationMessageRegressionTests
{
    [Fact]
    public void Compose_RejectsBlankRecipient_AndBlankContent()
    {
        NotificationMessage.Compose(" ", "Email", "Body").Error.Code.Should().Be("Notification.InvalidRecipient");
        NotificationMessage.Compose("STU-1", "Email", "   ").Error.Code.Should().Be("Notification.InvalidContent");
    }

    [Fact]
    public void Compose_InitializesPending_AndMarkAsSentTransitionsToSent()
    {
        var msg = NotificationMessage.Compose("STU-1", "Email", "Seat promoted").Value;
        msg.Status.Should().Be("Pending");

        msg.MarkAsSent();
        msg.Status.Should().Be("Sent");
    }
}
