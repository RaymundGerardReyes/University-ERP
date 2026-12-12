namespace Registrar.Application.Features.GetTranscriptRequests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Registrar.Application.Abstractions;

public sealed record TranscriptRequestItemDto(
    string Id,
    string Requester,
    string Type,
    string Purpose,
    string Status,
    DateTime RequestedOnUtc
);

public sealed record GetTranscriptRequestsQuery() : IRequest<IReadOnlyList<TranscriptRequestItemDto>>;

public sealed class GetTranscriptRequestsQueryHandler : IRequestHandler<GetTranscriptRequestsQuery, IReadOnlyList<TranscriptRequestItemDto>>
{
    private readonly IRegistrarRepository _repository;

    public GetTranscriptRequestsQueryHandler(IRegistrarRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<TranscriptRequestItemDto>> Handle(GetTranscriptRequestsQuery request, CancellationToken cancellationToken)
    {
        var items = await _repository.GetTranscriptRequestsAsync(cancellationToken);
        return items
            .Select(t => new TranscriptRequestItemDto(
                Id: t.Id.ToString(),
                Requester: t.StudentId.ToString(),
                Type: "Official Transcript",
                Purpose: t.Purpose,
                Status: t.RequestStatus,
                RequestedOnUtc: t.RequestedOnUtc))
            .ToList();
    }
}
