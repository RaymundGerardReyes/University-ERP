namespace Registrar.Application.Abstractions;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Registrar.Domain.Aggregates;

public interface IRegistrarRepository
{
    Task<IReadOnlyList<CourseSection>> GetFacultyScheduleAsync(string facultyId, CancellationToken cancellationToken = default);
    Task<CourseSection?> GetCourseSectionByIdAsync(string sectionId, CancellationToken cancellationToken = default);
    Task UpdateCourseSectionAsync(CourseSection section, CancellationToken cancellationToken = default);

    Task AddCourseRegistrationAsync(CourseRegistration registration, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CourseRegistration>> GetPendingCourseRegistrationsAsync(Guid studentId, string academicTerm, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CourseRegistration>> GetPendingValidationQueueAsync(CancellationToken cancellationToken = default);
    Task UpdateCourseRegistrationsAsync(IEnumerable<CourseRegistration> registrations, CancellationToken cancellationToken = default);

    Task AddTranscriptRequestAsync(TranscriptRequest request, CancellationToken cancellationToken = default);
    Task<TranscriptRequest?> GetTranscriptRequestByIdAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TranscriptRequest>> GetTranscriptRequestsAsync(CancellationToken cancellationToken = default);
    Task UpdateTranscriptRequestAsync(TranscriptRequest request, CancellationToken cancellationToken = default);

    Task<GraduationClearance?> GetGraduationClearanceByIdAsync(Guid clearanceId, CancellationToken cancellationToken = default);
    Task<GraduationClearance?> GetGraduationClearanceByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GraduationClearance>> GetPendingGraduationClearancesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GraduationClearance>> GetAllGraduationClearancesAsync(CancellationToken cancellationToken = default);
    Task AddGraduationClearanceAsync(GraduationClearance clearance, CancellationToken cancellationToken = default);
    Task UpdateGraduationClearanceAsync(GraduationClearance clearance, CancellationToken cancellationToken = default);
}
