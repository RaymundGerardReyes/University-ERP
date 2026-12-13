namespace MessCanteen.Application.Features.ReserveMeal;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MessCanteen.Application.Abstractions;
using MessCanteen.Domain.Aggregates;
using SharedKernel.Domain.Primitives;

public sealed record ReserveMealCommand(Guid StudentId, Guid MealPlanId, DateTime ReservationDate) : IRequest<Result<Guid>>;

public sealed class ReserveMealCommandHandler : IRequestHandler<ReserveMealCommand, Result<Guid>>
{
    private readonly IMessCanteenRepository _repository;

    public ReserveMealCommandHandler(IMessCanteenRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(ReserveMealCommand request, CancellationToken cancellationToken)
    {
        var reservationResult = MealReservation.Reserve(
            request.StudentId,
            request.MealPlanId,
            request.ReservationDate);

        if (reservationResult.IsFailure)
        {
            return Result<Guid>.Failure(reservationResult.Error);
        }

        await _repository.AddReservationAsync(reservationResult.Value, cancellationToken);
        return Result<Guid>.Success(reservationResult.Value.Id);
    }
}
