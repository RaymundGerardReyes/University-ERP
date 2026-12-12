namespace AcademicScheduling.Application.Features.GetStudentTimetable;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AcademicScheduling.Application.Abstractions;
using MediatR;

public sealed record TimetableEntryDto(string CourseCode, string Room, string DayOfWeek, string StartTime, string EndTime, string FacultyName);

public sealed record GetStudentTimetableQuery(Guid StudentId, string AcademicTerm) : IRequest<IReadOnlyList<TimetableEntryDto>>;

public sealed class GetStudentTimetableQueryHandler : IRequestHandler<GetStudentTimetableQuery, IReadOnlyList<TimetableEntryDto>>
{
    private readonly IAcademicSchedulingRepository _repository;

    public GetStudentTimetableQueryHandler(IAcademicSchedulingRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<TimetableEntryDto>> Handle(GetStudentTimetableQuery request, CancellationToken cancellationToken)
    {
        var timetable = new List<TimetableEntryDto>();
        var courses = await _repository.GetStudentTimetableAsync(request.StudentId.ToString(), cancellationToken);

        foreach (var course in courses)
        {
            var (dayOfWeek, startTime, endTime) = ParseSchedule(course.Schedule);
            timetable.Add(new TimetableEntryDto(
                course.CourseCode,
                course.Room,
                dayOfWeek,
                startTime,
                endTime,
                course.FacultyId.ToString()
            ));
        }

        return timetable;
    }

    private static (string DayOfWeek, string StartTime, string EndTime) ParseSchedule(string? schedule)
    {
        if (string.IsNullOrWhiteSpace(schedule))
        {
            return ("TBA", "TBA", "TBA");
        }

        var parts = schedule.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var day = parts[0];
        if (parts.Length == 2)
        {
            var times = parts[1].Split('-', 2, StringSplitOptions.TrimEntries);
            if (times.Length == 2)
            {
                return (day, times[0], times[1]);
            }
            return (day, parts[1], parts[1]);
        }

        return (day, schedule.Trim(), schedule.Trim());
    }
}
