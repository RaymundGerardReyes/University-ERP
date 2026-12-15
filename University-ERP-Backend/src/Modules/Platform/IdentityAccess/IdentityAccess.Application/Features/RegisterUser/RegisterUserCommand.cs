namespace IdentityAccess.Application.Features.RegisterUser;

using IdentityAccess.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;
using System;

public sealed record RegisterUserCommand(
    string Email,
    string FirstName,
    string LastName,
    string Password,
    string Role = User.DefaultRole
) : IRequest<Result<Guid>>;
