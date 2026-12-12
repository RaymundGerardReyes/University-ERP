namespace Examination.Infrastructure.Repositories;

using Examination.Application.Abstractions;
using Examination.Domain.Aggregates;
using Examination.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed class ExaminationRepository(ExaminationDbContext dbContext) : IExaminationRepository
{
    public async Task<IReadOnlyList<GradebookRecord>> GetGradebookBySectionAsync(string sectionId, CancellationToken cancellationToken)
    {
        return await dbContext.GradebookRecords
            .AsNoTracking()
            .Where(r => r.SectionId == sectionId)
            .ToListAsync(cancellationToken);
    }

    public async Task UpsertGradebookAsync(
        string sectionId,
        IReadOnlyDictionary<string, GradeSubmissionEntry> grades,
        CancellationToken cancellationToken = default)
    {
        var existingRecords = await dbContext.GradebookRecords
            .Where(r => r.SectionId == sectionId)
            .ToDictionaryAsync(r => r.StudentId, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var (studentId, entry) in grades)
        {
            if (existingRecords.TryGetValue(studentId, out var existing))
            {
                if (entry.Prelim.HasValue) existing.Prelim = entry.Prelim;
                if (entry.Midterm.HasValue) existing.Midterm = entry.Midterm;
                if (entry.Final.HasValue)
                {
                    existing.Final = entry.Final;
                    existing.Status = "Graded";
                }
            }
            else
            {
                await dbContext.GradebookRecords.AddAsync(new GradebookRecord
                {
                    Id = Guid.NewGuid().ToString(),
                    SectionId = sectionId,
                    StudentId = studentId,
                    StudentName = studentId,
                    Prelim = entry.Prelim,
                    Midterm = entry.Midterm,
                    Final = entry.Final,
                    Status = entry.Final.HasValue ? "Graded" : "Pending"
                }, cancellationToken);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddQuestionItemAsync(QuestionItem question, CancellationToken cancellationToken = default)
    {
        await dbContext.QuestionItems.AddAsync(question, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddExamResultAsync(ExamResult result, CancellationToken cancellationToken = default)
    {
        await dbContext.ExamResults.AddAsync(result, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExamResult>> GetExamResultsByStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        return await dbContext.ExamResults
            .AsNoTracking()
            .Where(r => r.StudentId == studentId)
            .ToListAsync(cancellationToken);
    }
}
