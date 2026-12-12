namespace Examination.Application.Features.CreateQuestion;

using Examination.Application.Abstractions;
using Examination.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Threading;
using System.Threading.Tasks;

public sealed record CreateQuestionCommand(string SubjectPool, string QuestionText, string BloomsTag) : IRequest<Result<Guid>>;

public sealed class CreateQuestionCommandHandler(IExaminationRepository? repository = null) : IRequestHandler<CreateQuestionCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateQuestionCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.SubjectPool) || string.IsNullOrWhiteSpace(request.QuestionText))
        {
            return Result<Guid>.Failure(new Error("Examination.InvalidQuestion", "SubjectPool and QuestionText are required."));
        }

        var created = QuestionItem.Create(request.SubjectPool.Trim(), request.QuestionText.Trim(), request.BloomsTag ?? string.Empty);
        if (created.IsFailure)
        {
            return Result<Guid>.Failure(created.Error);
        }

        if (repository is not null)
        {
            await repository.AddQuestionItemAsync(created.Value, cancellationToken);
        }

        return Result<Guid>.Success(created.Value.Id);
    }
}