namespace LearningManagement.Tests.Regression;

using System;
using FluentAssertions;
using LearningManagement.Application.Abstractions;
using LearningManagement.Infrastructure.Security;
using Xunit;

[Trait("Category", "Regression")]
public sealed class ScheduleTokenVerifierRegressionTests
{
    private const string Secret = "unit-test-lms-schedule-secret-key-2026";

    [Fact]
    public void VerifyScheduleToken_MatchesExactInterfaceParameterOrder_AndRejectsSwappedGuids()
    {
        var concrete = new ScheduleTokenVerifier(Secret);
        IScheduleTokenVerifier verifier = concrete;

        var assessmentId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var validToken = concrete.ComputeScheduleToken(assessmentId, studentId);

        verifier.VerifyScheduleToken(validToken, assessmentId, studentId).Should().BeTrue();
        verifier.VerifyScheduleToken(validToken, studentId, assessmentId).Should().BeFalse(
            "swapped (studentId, assessmentId) arguments must never validate");
        verifier.VerifyScheduleToken("not-valid-base64!!!", assessmentId, studentId).Should().BeFalse();
    }

    [Fact]
    public void VerifyOfflineSessionSignature_AcceptsValidWindow_AndRejectsClockSpoofingOrStaleReplay()
    {
        IScheduleTokenVerifier verifier = new ScheduleTokenVerifier(Secret);

        verifier.VerifyOfflineSessionSignature("outbox-001", DateTime.UtcNow.AddMinutes(-10)).Should().BeTrue();
        verifier.VerifyOfflineSessionSignature(" ", DateTime.UtcNow).Should().BeFalse();
        verifier.VerifyOfflineSessionSignature("outbox-002", DateTime.UtcNow.AddHours(2)).Should().BeFalse("future clock spoofing must fail");
        verifier.VerifyOfflineSessionSignature("outbox-003", DateTime.UtcNow.AddDays(-45)).Should().BeFalse("stale offline replay beyond 30 days must fail");
    }
}
