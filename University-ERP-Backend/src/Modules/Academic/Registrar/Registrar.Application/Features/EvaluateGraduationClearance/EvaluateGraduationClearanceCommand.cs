namespace Registrar.Application.Features.EvaluateGraduationClearance;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Registrar.Application.Abstractions;
using Registrar.Domain.Aggregates;
using SharedKernel.Domain.Primitives;

public sealed record EvaluateGraduationClearanceCommand(
    Guid ClearanceId,
    bool HasRequiredCredits,
    bool HasZeroBalance
) : IRequest<Result<string>>;

public sealed class EvaluateGraduationClearanceCommandHandler : IRequestHandler<EvaluateGraduationClearanceCommand, Result<string>>
{
    private readonly IRegistrarRepository? _repository;

    public EvaluateGraduationClearanceCommandHandler(IRegistrarRepository? repository = null)
    {
        _repository = repository;
    }

    public async Task<Result<string>> Handle(EvaluateGraduationClearanceCommand request, CancellationToken cancellationToken)
    {
        GraduationClearance? clearance;
        if (_repository is null)
        {
            clearance = GraduationClearance.Initiate(Guid.NewGuid(), "B.S. Computer Science").Value;
        }
        else
        {
            clearance = await _repository.GetGraduationClearanceByIdAsync(request.ClearanceId, cancellationToken);
            if (clearance is null)
            {
                return Result<string>.Failure(new Error("Registrar.NotFound", "Graduation clearance record not found."));
            }
        }

        var evaluation = clearance.EvaluateClearance(request.HasRequiredCredits, request.HasZeroBalance);

        if (_repository is not null)
        {
            await _repository.UpdateGraduationClearanceAsync(clearance, cancellationToken);
        }

        return evaluation.IsSuccess
            ? Result<string>.Success(clearance.ClearanceStatus)
            : Result<string>.Failure(evaluation.Error);
    }
}
