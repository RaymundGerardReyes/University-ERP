namespace MessCanteen.Application.Features.GetCanteenMetrics;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MessCanteen.Application.Abstractions;

public sealed record MealReservationDto(
    Guid Id,
    Guid StudentId,
    Guid MealPlanId,
    DateTime ReservationDate,
    string Status,
    DateTime CreatedOnUtc);

public sealed record CanteenMetricsDto(
    int ActivePlans,
    int MealsServedToday,
    decimal RevenueToday,
    IReadOnlyList<MealReservationDto> RecentOrders);

public sealed record GetCanteenMetricsQuery : IRequest<CanteenMetricsDto>;

public sealed record GetMealReservationsQuery : IRequest<IReadOnlyList<MealReservationDto>>;

public sealed class GetCanteenMetricsQueryHandler : IRequestHandler<GetCanteenMetricsQuery, CanteenMetricsDto>
{
    private readonly IMessCanteenRepository _repository;

    public GetCanteenMetricsQueryHandler(IMessCanteenRepository repository)
    {
        _repository = repository;
    }

    public async Task<CanteenMetricsDto> Handle(GetCanteenMetricsQuery request, CancellationToken cancellationToken)
    {
        var plans = await _repository.GetMealPlansAsync(cancellationToken);
        var reservations = await _repository.GetReservationsAsync(cancellationToken);
        var planCosts = plans.ToDictionary(p => p.Id, p => p.DailyCost);
        var today = DateTime.UtcNow.Date;

        var todayReservations = reservations.Where(r => r.ReservationDate.Date == today).ToList();
        var revenueToday = todayReservations.Sum(r => planCosts.TryGetValue(r.MealPlanId, out var cost) ? cost : 0m);

        var recent = reservations
            .Take(20)
            .Select(r => new MealReservationDto(r.Id, r.StudentId, r.MealPlanId, r.ReservationDate, r.Status, r.CreatedOnUtc))
            .ToList();

        return new CanteenMetricsDto(
            plans.Count(p => p.IsActive),
            todayReservations.Count,
            revenueToday,
            recent);
    }
}

public sealed class GetMealReservationsQueryHandler : IRequestHandler<GetMealReservationsQuery, IReadOnlyList<MealReservationDto>>
{
    private readonly IMessCanteenRepository _repository;

    public GetMealReservationsQueryHandler(IMessCanteenRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<MealReservationDto>> Handle(GetMealReservationsQuery request, CancellationToken cancellationToken)
    {
        var reservations = await _repository.GetReservationsAsync(cancellationToken);
        return reservations
            .Select(r => new MealReservationDto(r.Id, r.StudentId, r.MealPlanId, r.ReservationDate, r.Status, r.CreatedOnUtc))
            .ToList();
    }
}
