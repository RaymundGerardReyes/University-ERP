namespace StudentInformation.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using StudentInformation.Application.Abstractions;
using StudentInformation.Domain.Aggregates;
using StudentInformation.Infrastructure.Persistence;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public sealed class StudentAcademicRecordRepository : IStudentAcademicRecordRepository
{
    private readonly StudentInformationDbContext _dbContext;

    public StudentAcademicRecordRepository(StudentInformationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StudentAcademicRecord?> GetByStudentIdAsync(string studentId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.AcademicRecords
            .Include(r => r.CourseRecords)
            .FirstOrDefaultAsync(r => r.StudentId == studentId, cancellationToken);
    }

    public async Task AddAsync(StudentAcademicRecord record, CancellationToken cancellationToken = default)
    {
        await _dbContext.AcademicRecords.AddAsync(record, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(StudentAcademicRecord record, CancellationToken cancellationToken = default)
    {
        var rootEntry = _dbContext.Entry(record);
        if (rootEntry.State == EntityState.Detached)
        {
            _dbContext.AcademicRecords.Update(record);
        }

        foreach (var course in record.CourseRecords)
        {
            var entry = _dbContext.Entry(course);
            if (entry.State == EntityState.Detached)
            {
                entry.State = EntityState.Added;
            }
            else if (entry.State == EntityState.Modified && rootEntry.State != EntityState.Added)
            {
                var tracked = await _dbContext.AcademicRecords
                    .AsNoTracking()
                    .Where(r => r.Id == record.Id)
                    .SelectMany(r => r.CourseRecords)
                    .AnyAsync(c => c.Id == course.Id, cancellationToken);
                if (!tracked)
                {
                    entry.State = EntityState.Added;
                }
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StudentAcademicRecord>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.AcademicRecords
            .Include(r => r.CourseRecords)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }
}
