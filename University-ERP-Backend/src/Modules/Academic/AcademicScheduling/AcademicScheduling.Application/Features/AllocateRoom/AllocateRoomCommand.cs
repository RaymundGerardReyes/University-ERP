namespace AcademicScheduling.Application.Features.AllocateRoom;

using System;
using System.Threading;
using System.Threading.Tasks;
using AcademicScheduling.Application.Abstractions;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record AllocateRoomCommand(
    string RoomNumber,
    string CourseCode,
    string DayOfWeek,
    TimeSpan StartTime,
    TimeSpan EndTime,
    int ExpectedCapacity
) : IRequest<Result<Guid>>;

public sealed class AllocateRoomCommandHandler : IRequestHandler<AllocateRoomCommand, Result<Guid>>
{
    private readonly IAcademicSchedulingRepository _repository;

    public AllocateRoomCommandHandler(IAcademicSchedulingRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(AllocateRoomCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RoomNumber) || string.IsNullOrWhiteSpace(request.CourseCode) || string.IsNullOrWhiteSpace(request.DayOfWeek))
        {
            return Result<Guid>.Failure(new Error("Scheduling.InvalidInput", "RoomNumber, CourseCode, and DayOfWeek are required."));
        }

        if (request.StartTime >= request.EndTime)
        {
            return Result<Guid>.Failure(new Error("Scheduling.InvalidTime", "StartTime must be before EndTime."));
        }

        bool conflictExists = await _repository.HasRoomConflictAsync(
            request.RoomNumber, request.DayOfWeek, request.StartTime, request.EndTime, cancellationToken);

        if (conflictExists)
        {
            return Result<Guid>.Failure(new Error("Scheduling.Conflict", "Room is already booked for this time slot."));
        }

        var allocationId = Guid.NewGuid();
        var allocation = new AcademicScheduling.Domain.Aggregates.RoomAllocation
        {
            Id = allocationId,
            RoomNumber = request.RoomNumber,
            CourseCode = request.CourseCode,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            ExpectedCapacity = request.ExpectedCapacity
        };

        await _repository.AddRoomAllocationAsync(allocation, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(allocationId);
    }
}
