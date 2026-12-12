namespace Examination.Application.Abstractions;

using Examination.Domain.Aggregates;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public sealed record GradeSubmissionEntry(decimal? Prelim, decimal? Midterm, decimal? Final);

public interface IExaminationRepository
{
    Task<IReadOnlyList<GradebookRecord>> GetGradebookBySectionAsync(string sectionId, CancellationToken cancellationToken);
    Task UpsertGradebookAsync(string sectionId, IReadOnlyDictionary<string, GradeSubmissionEntry> grades, CancellationToken cancellationToken = default);
}
