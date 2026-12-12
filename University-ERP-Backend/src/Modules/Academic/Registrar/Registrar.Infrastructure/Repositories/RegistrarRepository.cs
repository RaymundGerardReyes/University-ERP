namespace Registrar.Infrastructure.Repositories;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using global::Registrar.Application.Abstractions;
using global::Registrar.Domain.Aggregates;
using global::Registrar.Infrastructure.Persistence;

public sealed class RegistrarRepository(RegistrarDbContext dbContext) : IRegistrarRepository
{
    public async Task<IReadOnlyList<CourseSection>> GetFacultyScheduleAsync(string facultyId, CancellationToken cancellationToken = default)
    {
        if (Guid.TryParse(facultyId, out var parsedGuid))
        {
            return await dbContext.CourseSections
                .AsNoTracking()
                .Where(cs => cs.FacultyId == parsedGuid)
                .ToListAsync(cancellationToken);
        }
        return Array.Empty<CourseSection>();
    }

    public async Task<CourseSection?> GetCourseSectionByIdAsync(string sectionId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseSections
            .FirstOrDefaultAsync(cs => cs.Id == sectionId, cancellationToken);
    }

    public async Task UpdateCourseSectionAsync(CourseSection section, CancellationToken cancellationToken = default)
    {
        dbContext.CourseSections.Update(section);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddCourseRegistrationAsync(CourseRegistration registration, CancellationToken cancellationToken = default)
    {
        await dbContext.CourseRegistrations.AddAsync(registration, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseRegistration>> GetPendingCourseRegistrationsAsync(Guid studentId, string academicTerm, CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseRegistrations
            .Where(r => r.StudentId == studentId && r.AcademicTerm == academicTerm && r.RegistrationStatus == "PendingValidation")
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseRegistration>> GetPendingValidationQueueAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.CourseRegistrations
            .AsNoTracking()
            .Where(r => r.RegistrationStatus == "PendingValidation")
            .OrderByDescending(r => r.RegisteredOnUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateCourseRegistrationsAsync(IEnumerable<CourseRegistration> registrations, CancellationToken cancellationToken = default)
    {
        dbContext.CourseRegistrations.UpdateRange(registrations);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddTranscriptRequestAsync(TranscriptRequest request, CancellationToken cancellationToken = default)
    {
        await dbContext.TranscriptRequests.AddAsync(request, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<TranscriptRequest?> GetTranscriptRequestByIdAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        return await dbContext.TranscriptRequests
            .FirstOrDefaultAsync(t => t.Id == requestId, cancellationToken);
    }

    public async Task<IReadOnlyList<TranscriptRequest>> GetTranscriptRequestsAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.TranscriptRequests
            .AsNoTracking()
            .OrderByDescending(t => t.RequestedOnUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateTranscriptRequestAsync(TranscriptRequest request, CancellationToken cancellationToken = default)
    {
        dbContext.TranscriptRequests.Update(request);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<GraduationClearance?> GetGraduationClearanceByIdAsync(Guid clearanceId, CancellationToken cancellationToken = default)
    {
        return await dbContext.GraduationClearances
            .FirstOrDefaultAsync(g => g.Id == clearanceId, cancellationToken);
    }

    public async Task<GraduationClearance?> GetGraduationClearanceByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        return await dbContext.GraduationClearances
            .FirstOrDefaultAsync(g => g.StudentId == studentId, cancellationToken);
    }

    public async Task<IReadOnlyList<GraduationClearance>> GetPendingGraduationClearancesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.GraduationClearances
            .AsNoTracking()
            .Where(g => g.ClearanceStatus != "Cleared_For_Graduation")
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GraduationClearance>> GetAllGraduationClearancesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.GraduationClearances
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task AddGraduationClearanceAsync(GraduationClearance clearance, CancellationToken cancellationToken = default)
    {
        await dbContext.GraduationClearances.AddAsync(clearance, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateGraduationClearanceAsync(GraduationClearance clearance, CancellationToken cancellationToken = default)
    {
        dbContext.GraduationClearances.Update(clearance);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
