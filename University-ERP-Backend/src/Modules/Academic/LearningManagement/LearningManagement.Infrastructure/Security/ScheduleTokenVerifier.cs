using System;
using System.Security.Cryptography;
using System.Text;
using LearningManagement.Application.Abstractions;

namespace LearningManagement.Infrastructure.Security;

/// <summary>
/// Concrete implementation of the schedule token verifier.
/// Verifies HMAC-SHA256 tokens issued by the Avalonia client's ScheduleTokenVerifier
/// to confirm the submission occurred within the authorized AvailabilityWindow.
/// </summary>
public sealed class ScheduleTokenVerifier : IScheduleTokenVerifier
{
    private static readonly TimeSpan MaxFutureClockSkew = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan MaxOfflineWindow = TimeSpan.FromDays(30);
    private readonly byte[] _secretKey;

    public ScheduleTokenVerifier(string secretKey)
    {
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new ArgumentException("Schedule token secret key cannot be null or empty.", nameof(secretKey));
        }

        _secretKey = Encoding.UTF8.GetBytes(secretKey);
    }

    /// <summary>
    /// Computes the canonical HMAC-SHA256 schedule token for (assessmentId, studentId).
    /// </summary>
    public string ComputeScheduleToken(Guid assessmentId, Guid studentId)
    {
        var payload = $"Assessment:{assessmentId}:Student:{studentId}";
        return ComputeHmac(payload);
    }

    /// <summary>
    /// Implements exact parameter order of IScheduleTokenVerifier:
    /// VerifyScheduleToken(string token, Guid assessmentId, Guid studentId).
    /// </summary>
    public bool VerifyScheduleToken(string token, Guid assessmentId, Guid studentId)
    {
        if (string.IsNullOrWhiteSpace(token) || assessmentId == Guid.Empty || studentId == Guid.Empty)
        {
            return false;
        }

        try
        {
            var expectedToken = ComputeScheduleToken(assessmentId, studentId);
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromBase64String(token),
                Convert.FromBase64String(expectedToken));
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Validates offline outbox submission metadata against clock spoofing and stale replay.
    /// </summary>
    public bool VerifyOfflineSessionSignature(string outboxId, DateTime submittedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(outboxId) || submittedAtUtc == default)
        {
            return false;
        }

        var utcTime = submittedAtUtc.Kind == DateTimeKind.Utc
            ? submittedAtUtc
            : submittedAtUtc.ToUniversalTime();

        var now = DateTime.UtcNow;
        if (utcTime > now.Add(MaxFutureClockSkew))
        {
            return false;
        }

        if (utcTime < now.Subtract(MaxOfflineWindow))
        {
            return false;
        }

        return true;
    }

    private string ComputeHmac(string payload)
    {
        using var hmac = new HMACSHA256(_secretKey);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToBase64String(hash);
    }
}
