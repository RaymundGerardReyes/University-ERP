namespace Finance.Application.Abstractions;

using Finance.Domain.Aggregates;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public interface IScholarshipRepository
{
    Task<IReadOnlyList<ScholarshipScheme>> GetSchemesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScholarshipApplication>> GetApplicationsAsync(CancellationToken cancellationToken = default);
    Task<ScholarshipApplication?> GetApplicationByIdOrCodeAsync(string idOrCode, CancellationToken cancellationToken = default);
    Task UpdateApplicationAsync(ScholarshipApplication application, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
