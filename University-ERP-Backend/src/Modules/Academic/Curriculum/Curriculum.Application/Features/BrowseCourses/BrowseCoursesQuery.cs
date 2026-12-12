namespace Curriculum.Application.Features.BrowseCourses;

using Curriculum.Application.Abstractions;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

// 1. DTO perfectly matching the React Frontend expectations
public sealed record CourseSectionDto(
    string SectionId, 
    string Code, 
    string Title, 
    int Credits, 
    string Schedule, 
    string Status
);

// 2. The Query
public sealed record BrowseCoursesQuery(string TermId) : IRequest<IReadOnlyList<CourseSectionDto>>;

// 3. The Handler
public sealed class BrowseCoursesQueryHandler : IRequestHandler<BrowseCoursesQuery, IReadOnlyList<CourseSectionDto>>
{
    private readonly ICourseDefinitionRepository? _courseRepository;

    public BrowseCoursesQueryHandler(ICourseDefinitionRepository? courseRepository = null)
    {
        _courseRepository = courseRepository;
    }

    public async Task<IReadOnlyList<CourseSectionDto>> Handle(BrowseCoursesQuery request, CancellationToken cancellationToken)
    {
        if (_courseRepository != null)
        {
            var courses = await _courseRepository.GetAllAsync(cancellationToken);
            return courses
                .OrderBy(c => c.Code)
                .Select(c => new CourseSectionDto(
                    SectionId: $"SEC-{c.Code}",
                    Code: c.Code,
                    Title: c.Title,
                    Credits: c.Units,
                    Schedule: string.IsNullOrWhiteSpace(request.TermId) ? "TBA" : $"{request.TermId} Schedule",
                    Status: "OPEN"))
                .ToList();
        }

        var fallbackCatalog = new List<CourseSectionDto>
        {
            new("SEC-101", "CS101", "Introduction to Programming", 3, "MWF 9:00 AM", "OPEN"),
            new("SEC-102", "CS305", "Database Management Systems", 4, "TTh 1:00 PM", "FULL"),
            new("SEC-103", "ENG101", "College Writing", 3, "MWF 11:00 AM", "OPEN"),
            new("SEC-104", "MATH201", "Linear Algebra", 4, "TTh 8:00 AM", "OPEN")
        };

        return fallbackCatalog;
    }
}
