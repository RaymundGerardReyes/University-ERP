namespace Enrollment.Infrastructure.Repositories;

using Enrollment.Application.Abstractions;
using Enrollment.Domain.Aggregates;
using Enrollment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed class WaitlistRepository(EnrollmentDbContext dbContext) : IWaitlistRepository
{
    public async Task<WaitlistEntry?> GetNextPendingEntryAsync(
        string sectionId,
        string termId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.WaitlistEntries
            .Where(w => w.SectionId == sectionId && w.TermId == termId && w.Status == "PENDING")
            .OrderBy(w => w.RequestedOnUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(WaitlistEntry entry, CancellationToken cancellationToken = default)
    {
        await dbContext.WaitlistEntries.AddAsync(entry, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(WaitlistEntry entry, CancellationToken cancellationToken = default)
    {
        if (dbContext.Entry(entry).State == EntityState.Detached)
        {
            dbContext.WaitlistEntries.Update(entry);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
