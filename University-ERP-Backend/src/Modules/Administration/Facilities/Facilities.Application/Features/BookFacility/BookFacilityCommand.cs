namespace Facilities.Application.Features.BookFacility;

using System;
using System.Threading;
using System.Threading.Tasks;
using Facilities.Application.Abstractions;
using Facilities.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record BookFacilityCommand(
    string? FacilityId,
    DateTime StartTime,
    DateTime EndTime,
    string? RoomName = null,
    string? ReservedBy = null) : IRequest<Result<Guid>>;

public sealed class BookFacilityCommandHandler : IRequestHandler<BookFacilityCommand, Result<Guid>>
{
    private readonly IFacilityReservationRepository _repository;

    public BookFacilityCommandHandler(IFacilityReservationRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(BookFacilityCommand request, CancellationToken cancellationToken)
    {
        var roomName = !string.IsNullOrWhiteSpace(request.RoomName)
            ? request.RoomName.Trim()
            : request.FacilityId?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(roomName))
        {
            return Result<Guid>.Failure(new Error("Facilities.InvalidRoom", "Room name or facility ID is required."));
        }

        var reservedBy = string.IsNullOrWhiteSpace(request.ReservedBy)
            ? "System"
            : request.ReservedBy.Trim();

        var reservationResult = FacilityReservation.Book(roomName, reservedBy, request.StartTime, request.EndTime);
        if (reservationResult.IsFailure)
        {
            return Result<Guid>.Failure(reservationResult.Error);
        }

        var hasConflict = await _repository.HasConflictAsync(roomName, request.StartTime, request.EndTime, cancellationToken);
        if (hasConflict)
        {
            return Result<Guid>.Failure(new Error(
                "Facilities.RoomConflict",
                $"Room '{roomName}' is already reserved during the requested time window."));
        }

        await _repository.AddAsync(reservationResult.Value, cancellationToken);
        return Result<Guid>.Success(reservationResult.Value.Id);
    }
}
