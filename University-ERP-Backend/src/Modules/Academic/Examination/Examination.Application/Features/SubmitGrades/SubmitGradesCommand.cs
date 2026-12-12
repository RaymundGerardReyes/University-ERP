namespace Examination.Application.Features.SubmitGrades;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Academic;
using Examination.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record SubmitGradesCommand(string SectionId, object GradesData) : IRequest<Result<bool>>;

public sealed class SubmitGradesCommandHandler : IRequestHandler<SubmitGradesCommand, Result<bool>>
{
    private readonly IExaminationRepository? _repository;
    private readonly IPublisher? _publisher;

    public SubmitGradesCommandHandler(
        IExaminationRepository? repository = null,
        IPublisher? publisher = null)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<Result<bool>> Handle(SubmitGradesCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.SectionId))
        {
            return Result<bool>.Failure(new Error("Examination.InvalidSection", "SectionId is required."));
        }

        if (_repository is null && _publisher is null)
        {
            return Result<bool>.Success(true);
        }

        var parsedGrades = ParseGradesPayload(request.GradesData);
        if (parsedGrades.Count == 0)
        {
            return Result<bool>.Failure(new Error("Examination.EmptyGrades", "At least one student grade entry is required."));
        }

        var finalGrades = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        foreach (var (studentId, entry) in parsedGrades)
        {
            if (IsOutOfRange(entry.Prelim) || IsOutOfRange(entry.Midterm) || IsOutOfRange(entry.Final))
            {
                return Result<bool>.Failure(new Error(
                    "Examination.InvalidGrade",
                    $"Grade values for student '{studentId}' must be between 0 and 100."));
            }

            if (entry.Final.HasValue)
            {
                finalGrades[studentId] = entry.Final.Value;
            }
        }

        if (_repository is not null)
        {
            await _repository.UpsertGradebookAsync(request.SectionId, parsedGrades, cancellationToken);
        }

        if (_publisher is not null && finalGrades.Count > 0)
        {
            await _publisher.Publish(new GradesPostedIntegrationEvent(
                Guid.NewGuid(),
                DateTime.UtcNow,
                request.SectionId,
                finalGrades), cancellationToken);
        }

        return Result<bool>.Success(true);
    }

    private static bool IsOutOfRange(decimal? value) => value.HasValue && (value.Value < 0m || value.Value > 100m);

    private static Dictionary<string, GradeSubmissionEntry> ParseGradesPayload(object? raw)
    {
        var result = new Dictionary<string, GradeSubmissionEntry>(StringComparer.OrdinalIgnoreCase);
        if (raw is null) return result;

        if (raw is IReadOnlyDictionary<string, GradeSubmissionEntry> typedReadOnly)
        {
            foreach (var kv in typedReadOnly) result[kv.Key] = kv.Value;
            return result;
        }

        if (raw is IDictionary<string, GradeSubmissionEntry> typedDict)
        {
            foreach (var kv in typedDict) result[kv.Key] = kv.Value;
            return result;
        }

        JsonElement root;
        if (raw is JsonElement je)
        {
            root = je;
        }
        else
        {
            root = JsonSerializer.SerializeToElement(raw);
        }

        if (root.ValueKind != JsonValueKind.Object) return result;

        // Support wrapped payloads like { grades: { ... } } or { payload: { ... } }
        if (TryGetPropertyIgnoreCase(root, "grades", out var wrappedGrades) && wrappedGrades.ValueKind == JsonValueKind.Object)
        {
            root = wrappedGrades;
        }
        else if (TryGetPropertyIgnoreCase(root, "payload", out var wrappedPayload) && wrappedPayload.ValueKind == JsonValueKind.Object)
        {
            root = wrappedPayload;
        }

        foreach (var prop in root.EnumerateObject())
        {
            if (prop.Value.ValueKind == JsonValueKind.Object)
            {
                var prelim = TryExtractDecimal(prop.Value, "prelim");
                var midterm = TryExtractDecimal(prop.Value, "midterm");
                var final = TryExtractDecimal(prop.Value, "final");
                if (prelim.HasValue || midterm.HasValue || final.HasValue)
                {
                    result[prop.Name] = new GradeSubmissionEntry(prelim, midterm, final);
                }
            }
            else
            {
                var directFinal = ParseDecimalElement(prop.Value);
                if (directFinal.HasValue)
                {
                    result[prop.Name] = new GradeSubmissionEntry(null, null, directFinal);
                }
            }
        }

        return result;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static decimal? TryExtractDecimal(JsonElement obj, string propertyName)
    {
        return TryGetPropertyIgnoreCase(obj, propertyName, out var el) ? ParseDecimalElement(el) : null;
    }

    private static decimal? ParseDecimalElement(JsonElement el)
    {
        if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var num)) return num;
        if (el.ValueKind == JsonValueKind.String)
        {
            var str = el.GetString();
            if (!string.IsNullOrWhiteSpace(str) &&
                decimal.TryParse(str, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
        }
        return null;
    }
}
