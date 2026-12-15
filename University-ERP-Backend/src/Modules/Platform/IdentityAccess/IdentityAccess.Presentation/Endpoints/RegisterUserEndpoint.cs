namespace IdentityAccess.Presentation.Endpoints;

using IdentityAccess.Application.Features.RegisterUser;
using IdentityAccess.Domain.Aggregates;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

public sealed record RegisterUserRequest(
    string Email,
    string FirstName,
    string LastName,
    string Password
);

[ApiController]
[Route("api/v1/platform/identity")]
[Microsoft.AspNetCore.Authorization.AllowAnonymous]
public sealed class RegisterUserEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public RegisterUserEndpoint(ISender sender) => _sender = sender;

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterUserRequest request, CancellationToken cancellationToken)
    {
        // Public anonymous registration ALWAYS assigns the least-privileged Applicant role
        var command = new RegisterUserCommand(
            request.Email,
            request.FirstName,
            request.LastName,
            request.Password,
            IdentityAccess.Domain.Aggregates.User.DefaultRole);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { UserId = result.Value })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}
