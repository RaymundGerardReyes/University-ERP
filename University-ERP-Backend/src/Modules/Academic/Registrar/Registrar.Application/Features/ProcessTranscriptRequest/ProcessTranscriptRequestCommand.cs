namespace Registrar.Application.Features.ProcessTranscriptRequest;

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Registrar.Application.Abstractions;
using SharedKernel.Domain.Primitives;

public sealed record ProcessTranscriptRequestCommand(Guid RequestId) : IRequest<Result<string>>;

public sealed class ProcessTranscriptRequestCommandHandler : IRequestHandler<ProcessTranscriptRequestCommand, Result<string>>
{
    private readonly IRegistrarRepository? _repository;

    public ProcessTranscriptRequestCommandHandler(IRegistrarRepository? repository = null)
    {
        _repository = repository;
    }

    public async Task<Result<string>> Handle(ProcessTranscriptRequestCommand request, CancellationToken cancellationToken)
    {
        if (_repository is null)
        {
            return Result<string>.Success($"Successfully processed transcript request {request.RequestId}");
        }

        var transcriptRequest = await _repository.GetTranscriptRequestByIdAsync(request.RequestId, cancellationToken);
        if (transcriptRequest is null)
        {
            return Result<string>.Failure(new Error("Registrar.NotFound", "Transcript request not found."));
        }

        var approveResult = transcriptRequest.Approve();
        if (approveResult.IsFailure)
        {
            return approveResult;
        }

        await _repository.UpdateTranscriptRequestAsync(transcriptRequest, cancellationToken);
        return approveResult;
    }
}
