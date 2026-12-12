namespace AcademicScheduling.Application.Features.SubmitAttendance;

using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AcademicScheduling.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record SubmitAttendanceCommand(string SectionId, object AttendanceData) : IRequest<Result<bool>>;

public sealed class SubmitAttendanceCommandHandler : IRequestHandler<SubmitAttendanceCommand, Result<bool>>
{
    private readonly IAcademicSchedulingRepository _repository;

    public SubmitAttendanceCommandHandler(IAcademicSchedulingRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<bool>> Handle(SubmitAttendanceCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.SectionId))
        {
            return Result<bool>.Failure(new Error("Scheduling.InvalidSection", "SectionId is required."));
        }

        string serializedJson = request.AttendanceData switch
        {
            null => "{}",
            JsonElement je => je.GetRawText(),
            string s when !string.IsNullOrWhiteSpace(s) => s,
            _ => JsonSerializer.Serialize(request.AttendanceData)
        };

        var record = new AcademicScheduling.Domain.Aggregates.AttendanceRecord
        {
            Id = Guid.NewGuid(),
            SectionId = request.SectionId,
            Data = serializedJson,
            SubmittedAtUtc = DateTime.UtcNow
        };

        await _repository.AddAttendanceRecordAsync(record, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
