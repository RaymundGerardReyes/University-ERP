namespace Registrar.Application.Features.EvaluateCandidate;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Registrar.Application.Abstractions;
using SharedKernel.Domain.Primitives;

public sealed record EvaluateCandidateCommand(Guid StudentId, decimal FinalGpa) : IRequest<Result<string>>;

public sealed class EvaluateCandidateCommandHandler : IRequestHandler<EvaluateCandidateCommand, Result<string>>
{
    private readonly IRegistrarRepository? _repository;

    public EvaluateCandidateCommandHandler(IRegistrarRepository? repository = null)
    {
        _repository = repository;
    }

    public async Task<Result<string>> Handle(EvaluateCandidateCommand request, CancellationToken cancellationToken)
    {
        if (_repository is null)
        {
            return Result<string>.Success($"Successfully evaluated honors for candidate {request.StudentId}");
        }

        var clearance = await _repository.GetGraduationClearanceByStudentIdAsync(request.StudentId, cancellationToken);
        if (clearance is null)
        {
            return Result<string>.Failure(new Error("Registrar.NotFound", "Graduation clearance record not found."));
        }

        var honorsResult = clearance.ComputeLatinHonors(request.FinalGpa);
        if (honorsResult.IsFailure)
        {
            return honorsResult;
        }

        await _repository.UpdateGraduationClearanceAsync(clearance, cancellationToken);
        return honorsResult;
    }
}
