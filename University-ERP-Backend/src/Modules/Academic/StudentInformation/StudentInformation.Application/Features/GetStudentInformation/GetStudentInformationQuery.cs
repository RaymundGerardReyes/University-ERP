using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using StudentInformation.Application.Abstractions;
using StudentInformation.Domain.ValueObjects;

namespace StudentInformation.Application.Features.GetStudentInformation;

public sealed record StudentProfileDto(
    string Id,
    string FirstName,
    string LastName,
    string Email,
    string ProgramName,
    int CurrentSemester,
    double Cgpa,
    int TotalCreditsEarned,
    int EnrollmentYear,
    string PhoneNumber
);

public sealed record EnrollmentDto(
    string CourseCode,
    string CourseName,
    int Credits,
    string Status,
    string? Grade
);

public sealed record GetStudentProfileQuery(string StudentId) : IRequest<StudentProfileDto>;
public sealed record GetStudentEnrollmentsQuery(string StudentId) : IRequest<IReadOnlyList<EnrollmentDto>>;

public sealed class GetStudentProfileQueryHandler : IRequestHandler<GetStudentProfileQuery, StudentProfileDto>
{
    private readonly IStudentAcademicRecordRepository? _academicRecordRepository;
    private readonly IStudentRepository? _studentRepository;

    public GetStudentProfileQueryHandler(
        IStudentAcademicRecordRepository? academicRecordRepository = null,
        IStudentRepository? studentRepository = null)
    {
        _academicRecordRepository = academicRecordRepository;
        _studentRepository = studentRepository;
    }

    public async Task<StudentProfileDto> Handle(GetStudentProfileQuery request, CancellationToken cancellationToken)
    {
        if (_academicRecordRepository is null && _studentRepository is null)
        {
            return new StudentProfileDto(
                request.StudentId,
                "Student",
                request.StudentId,
                $"student.{request.StudentId.ToLowerInvariant()}@university.edu",
                "Unassigned Program",
                1,
                0.0,
                0,
                DateTime.UtcNow.Year,
                string.Empty);
        }

        var record = _academicRecordRepository is not null
            ? await _academicRecordRepository.GetByStudentIdAsync(request.StudentId, cancellationToken)
            : null;

        Domain.Aggregates.Student? student = null;
        if (_studentRepository is not null)
        {
            if (Guid.TryParse(request.StudentId, out var studentGuid))
            {
                student = await _studentRepository.GetByIdAsync(StudentId.From(studentGuid), cancellationToken);
            }
            else
            {
                student = await _studentRepository.GetByEnrollmentNumberAsync(request.StudentId, cancellationToken);
            }

            if (record is null && student is not null && _academicRecordRepository is not null)
            {
                record = await _academicRecordRepository.GetByStudentIdAsync(student.EnrollmentNumber, cancellationToken);
            }
        }

        var resolvedId = student?.EnrollmentNumber ?? record?.StudentId ?? request.StudentId;
        var earnedUnits = record?.TotalEarnedUnits ?? 0;
        var currentSemester = Math.Max(1, (earnedUnits / 18) + 1);
        var enrollmentYear = student?.EnrolledOnUtc.Year ?? DateTime.UtcNow.Year;
        var emailHandle = resolvedId.ToLowerInvariant().Replace(" ", ".");
        var firstName = !string.IsNullOrWhiteSpace(student?.FirstName) ? student.FirstName : "Enrolled";
        var lastName = !string.IsNullOrWhiteSpace(student?.LastName) ? student.LastName : resolvedId;
        var programName = !string.IsNullOrWhiteSpace(student?.ProgramCode)
            ? student.ProgramCode
            : (record?.AcademicStanding ?? "GOOD");

        return new StudentProfileDto(
            Id: resolvedId,
            FirstName: firstName,
            LastName: lastName,
            Email: $"student.{emailHandle}@university.edu",
            ProgramName: programName,
            CurrentSemester: currentSemester,
            Cgpa: (double)(record?.CumulativeGpa ?? 0m),
            TotalCreditsEarned: earnedUnits,
            EnrollmentYear: enrollmentYear,
            PhoneNumber: student?.PhoneNumber ?? string.Empty
        );
    }
}

public sealed class GetStudentEnrollmentsQueryHandler : IRequestHandler<GetStudentEnrollmentsQuery, IReadOnlyList<EnrollmentDto>>
{
    private readonly IStudentAcademicRecordRepository? _academicRecordRepository;
    private readonly IStudentRepository? _studentRepository;

    public GetStudentEnrollmentsQueryHandler(
        IStudentAcademicRecordRepository? academicRecordRepository = null,
        IStudentRepository? studentRepository = null)
    {
        _academicRecordRepository = academicRecordRepository;
        _studentRepository = studentRepository;
    }

    public async Task<IReadOnlyList<EnrollmentDto>> Handle(GetStudentEnrollmentsQuery request, CancellationToken cancellationToken)
    {
        if (_academicRecordRepository is null)
        {
            return Array.Empty<EnrollmentDto>();
        }

        var record = await _academicRecordRepository.GetByStudentIdAsync(request.StudentId, cancellationToken);

        if (record is null && _studentRepository is not null && Guid.TryParse(request.StudentId, out var studentGuid))
        {
            var student = await _studentRepository.GetByIdAsync(StudentId.From(studentGuid), cancellationToken);
            if (student is not null)
            {
                record = await _academicRecordRepository.GetByStudentIdAsync(student.EnrollmentNumber, cancellationToken);
            }
        }

        if (record is null)
        {
            return Array.Empty<EnrollmentDto>();
        }

        return record.CourseRecords
            .Select(c => new EnrollmentDto(
                CourseCode: c.CourseCode,
                CourseName: $"{c.CourseCode} ({c.SectionId})",
                Credits: c.Credits,
                Status: c.IsGraded ? "Completed" : "Active",
                Grade: c.Grade?.ToString("F2")))
            .ToList();
    }
}
