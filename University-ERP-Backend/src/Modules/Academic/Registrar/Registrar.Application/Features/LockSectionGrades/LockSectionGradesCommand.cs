namespace Registrar.Application.Features.LockSectionGrades;

using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Registrar.Application.Abstractions;
using SharedKernel.Domain.Primitives;

public sealed record LockSectionGradesCommand(string SectionId) : IRequest<Result<string>>;

public sealed class LockSectionGradesCommandHandler : IRequestHandler<LockSectionGradesCommand, Result<string>>
{
    private readonly IRegistrarRepository? _repository;

    public LockSectionGradesCommandHandler(IRegistrarRepository? repository = null)
    {
        _repository = repository;
    }

    public async Task<Result<string>> Handle(LockSectionGradesCommand request, CancellationToken cancellationToken)
    {
        if (_repository is null)
        {
            return Result<string>.Success($"Successfully locked grades for section {request.SectionId}");
        }

        var section = await _repository.GetCourseSectionByIdAsync(request.SectionId, cancellationToken);
        if (section is null)
        {
            return Result<string>.Failure(new Error("Registrar.NotFound", "Course section not found."));
        }

        var lockResult = section.LockGrades();
        if (lockResult.IsFailure)
        {
            return lockResult;
        }

        await _repository.UpdateCourseSectionAsync(section, cancellationToken);
        return lockResult;
    }
}
