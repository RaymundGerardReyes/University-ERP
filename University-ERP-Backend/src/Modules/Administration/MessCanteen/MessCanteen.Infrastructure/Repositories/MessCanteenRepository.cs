namespace MessCanteen.Infrastructure.Repositories;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MessCanteen.Application.Abstractions;
using MessCanteen.Domain.Aggregates;
using MessCanteen.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public sealed class MessCanteenRepository : IMessCanteenRepository
{
    private readonly MessCanteenDbContext _dbContext;

    public MessCanteenRepository(MessCanteenDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddMealPlanAsync(MealPlan plan, CancellationToken cancellationToken = default)
    {
        await _dbContext.MealPlans.AddAsync(plan, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MealPlan>> GetMealPlansAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.MealPlans
            .AsNoTracking()
            .OrderBy(p => p.PlanName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddReservationAsync(MealReservation reservation, CancellationToken cancellationToken = default)
    {
        await _dbContext.MealReservations.AddAsync(reservation, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MealReservation>> GetReservationsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.MealReservations
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedOnUtc)
            .ToListAsync(cancellationToken);
    }
}
