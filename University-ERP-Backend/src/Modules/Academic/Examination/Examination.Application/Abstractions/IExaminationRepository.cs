namespace Examination.Application.Abstractions;

using Examination.Domain.Aggregates;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public sealed record GradeSubmissionEntry(decimal? Prelim, decimal? Midterm, decimal? Final);

public interface IExaminationRepository
{
    Task<IReadOnlyList<GradebookRecord>> GetGradebookBySectionAsync(string sectionId, CancellationToken cancellationToken);
    Task UpsertGradebookAsync(string sectionId, IReadOnlyDictionary<string, GradeSubmissionEntry> grades, CancellationToken cancellationToken = default);
    Task AddQuestionItemAsync(QuestionItem question, CancellationToken cancellationToken = default) => Task.CompletedTask;
    Task AddExamResultAsync(ExamResult result, CancellationToken cancellationToken = default) => Task.CompletedTask;
    Task<IReadOnlyList<ExamResult>> GetExamResultsByStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ExamResult>>(Array.Empty<ExamResult>());
}
