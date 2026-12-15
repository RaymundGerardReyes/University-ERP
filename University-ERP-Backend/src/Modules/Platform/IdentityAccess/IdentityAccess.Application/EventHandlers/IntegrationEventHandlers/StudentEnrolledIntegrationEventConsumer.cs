namespace IdentityAccess.Application.EventHandlers.IntegrationEventHandlers;

using global::Contracts.IntegrationEvents.StudentLifecycle;
using IdentityAccess.Application.Features.RegisterUser;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;

public sealed class StudentEnrolledIntegrationEventConsumer : INotificationHandler<StudentEnrolledIntegrationEvent>
{
    private readonly ISender _sender;
    private readonly ILogger<StudentEnrolledIntegrationEventConsumer> _logger;

    public StudentEnrolledIntegrationEventConsumer(ISender sender, ILogger<StudentEnrolledIntegrationEventConsumer> logger)
    {
        _sender = sender;
        _logger = logger;
    }

    public async Task Handle(StudentEnrolledIntegrationEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Auto-provisioning Identity for newly enrolled student: {StudentId}", notification.GeneratedStudentId);

        var institutionalEmail = $"student.{notification.GeneratedStudentId.ToLowerInvariant()}@university.edu";

        var command = new RegisterUserCommand(
            institutionalEmail,
            "New",
            "Student",
            "Welcome@2026!",
            Role: "Student"
        );

        await _sender.Send(command, cancellationToken);
    }
}
