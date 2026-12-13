namespace MessCanteen.Application.Abstractions;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MessCanteen.Domain.Aggregates;

public interface IMessCanteenRepository
{
    Task AddMealPlanAsync(MealPlan plan, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MealPlan>> GetMealPlansAsync(CancellationToken cancellationToken = default);
    Task AddReservationAsync(MealReservation reservation, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MealReservation>> GetReservationsAsync(CancellationToken cancellationToken = default);
}
