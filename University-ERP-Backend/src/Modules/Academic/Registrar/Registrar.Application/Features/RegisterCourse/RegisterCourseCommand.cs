namespace Registrar.Application.Features.RegisterCourse;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Registrar.Application.Abstractions;
using Registrar.Domain.Aggregates;
using SharedKernel.Domain.Primitives;

public sealed record RegisterCourseCommand(
    Guid StudentId,
    string CourseCode,
    string AcademicTerm
) : IRequest<Result<Guid>>;

public sealed class RegisterCourseCommandHandler : IRequestHandler<RegisterCourseCommand, Result<Guid>>
{
    private readonly IRegistrarRepository? _repository;

    public RegisterCourseCommandHandler(IRegistrarRepository? repository = null)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(RegisterCourseCommand request, CancellationToken cancellationToken)
    {
        if (request.StudentId == Guid.Empty)
        {
            return Result<Guid>.Failure(new Error("Registrar.InvalidStudent", "StudentId is required."));
        }

        if (string.IsNullOrWhiteSpace(request.AcademicTerm))
        {
            return Result<Guid>.Failure(new Error("Registrar.InvalidTerm", "AcademicTerm is required."));
        }

        var registrationResult = CourseRegistration.Register(request.StudentId, request.CourseCode, request.AcademicTerm);
        if (registrationResult.IsFailure)
        {
            return Result<Guid>.Failure(registrationResult.Error);
        }

        if (_repository is not null)
        {
            await _repository.AddCourseRegistrationAsync(registrationResult.Value, cancellationToken);
        }

        return Result<Guid>.Success(registrationResult.Value.Id);
    }
}
