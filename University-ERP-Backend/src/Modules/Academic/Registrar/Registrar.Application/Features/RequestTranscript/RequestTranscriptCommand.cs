namespace Registrar.Application.Features.RequestTranscript;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Registrar.Application.Abstractions;
using Registrar.Domain.Aggregates;
using SharedKernel.Domain.Primitives;

public sealed record RequestTranscriptCommand(Guid StudentId, string Purpose) : IRequest<Result<Guid>>;

public sealed class RequestTranscriptCommandHandler : IRequestHandler<RequestTranscriptCommand, Result<Guid>>
{
    private readonly IRegistrarRepository? _repository;

    public RequestTranscriptCommandHandler(IRegistrarRepository? repository = null)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(RequestTranscriptCommand request, CancellationToken cancellationToken)
    {
        if (request.StudentId == Guid.Empty)
        {
            return Result<Guid>.Failure(new Error("Registrar.InvalidStudent", "StudentId is required."));
        }

        var createResult = TranscriptRequest.Create(request.StudentId, request.Purpose);
        if (createResult.IsFailure)
        {
            return Result<Guid>.Failure(createResult.Error);
        }

        if (_repository is not null)
        {
            await _repository.AddTranscriptRequestAsync(createResult.Value, cancellationToken);
        }

        return Result<Guid>.Success(createResult.Value.Id);
    }
}
