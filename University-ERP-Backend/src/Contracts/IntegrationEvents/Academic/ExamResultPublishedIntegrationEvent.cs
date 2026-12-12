namespace Contracts.IntegrationEvents.Academic;

using MediatR;
using System;

public sealed record ExamResultPublishedIntegrationEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid ExamResultId,
    Guid AssessmentId,
    Guid StudentId,
    string CourseCode,
    decimal Score,
    string Grade
) : INotification;
