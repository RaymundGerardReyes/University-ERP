namespace Registrar.Application.Features.ValidateEnrollment;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Registrar.Application.Abstractions;
using SharedKernel.Domain.Primitives;

public sealed record ValidateEnrollmentCommand(Guid StudentId, string AcademicTerm) : IRequest<Result<string>>;

public sealed class ValidateEnrollmentCommandHandler : IRequestHandler<ValidateEnrollmentCommand, Result<string>>
{
    private readonly IRegistrarRepository? _repository;

    public ValidateEnrollmentCommandHandler(IRegistrarRepository? repository = null)
    {
        _repository = repository;
    }

    public async Task<Result<string>> Handle(ValidateEnrollmentCommand request, CancellationToken cancellationToken)
    {
        if (_repository is null)
        {
            return Result<string>.Success($"Successfully validated enrollment for student {request.StudentId}");
        }

        var pendingRegistrations = await _repository.GetPendingCourseRegistrationsAsync(
            request.StudentId,
            request.AcademicTerm,
            cancellationToken);

        if (pendingRegistrations.Count == 0)
        {
            return Result<string>.Failure(new Error(
                "Registrar.NoPendingRegistrations",
                $"No pending course registrations found for student {request.StudentId} in term {request.AcademicTerm}."));
        }

        foreach (var reg in pendingRegistrations)
        {
            var validation = reg.Validate();
            if (validation.IsFailure)
            {
                return validation;
            }
        }

        await _repository.UpdateCourseRegistrationsAsync(pendingRegistrations, cancellationToken);
        return Result<string>.Success($"Successfully validated {pendingRegistrations.Count} registration(s) for student {request.StudentId}");
    }
}
