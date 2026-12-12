namespace StudentInformation.Application.Abstractions;

using StudentInformation.Domain.Aggregates;
using StudentInformation.Domain.ValueObjects;

/// <summary>
/// Repository interface for Student aggregate persistence.
/// </summary>
public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(StudentId id, CancellationToken cancellationToken = default);
    Task<Student?> GetByEnrollmentNumberAsync(string enrollmentNumber, CancellationToken cancellationToken = default) => Task.FromResult<Student?>(null);
    Task<bool> IsEnrollmentNumberUniqueAsync(string enrollmentNumber, CancellationToken cancellationToken = default);
    Task AddAsync(Student student, CancellationToken cancellationToken = default);
    Task UpdateAsync(Student student, CancellationToken cancellationToken = default);
    Task<System.Collections.Generic.IReadOnlyList<FacultyAdvisee>> GetAdviseesByFacultyIdAsync(System.Guid facultyId, CancellationToken cancellationToken = default);
}
