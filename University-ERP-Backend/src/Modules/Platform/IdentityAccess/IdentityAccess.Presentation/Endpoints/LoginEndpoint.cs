namespace IdentityAccess.Presentation.Endpoints;

using IdentityAccess.Application.Features.AuthenticateUser;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/platform/identity")]
[Microsoft.AspNetCore.Authorization.AllowAnonymous]
public class LoginEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public LoginEndpoint(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] AuthenticateUserQuery query, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(query, cancellationToken);

        if (result.IsSuccess)
        {
            var host = Request.Host.Host;
            var isLocalOrIp = string.IsNullOrWhiteSpace(host)
                || host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
                || IPAddress.TryParse(host, out _);

            string? domain = null;
            if (!isLocalOrIp)
            {
                var parts = host.Split('.');
                if (parts.Length >= 2)
                {
                    domain = "." + parts[^2] + "." + parts[^1];
                }
            }

            // Omit Domain on localhost/IPs per RFC 6265; set cross-subdomain cookie only on real domains
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps || !isLocalOrIp,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddHours(8),
                Domain = domain
            };

            Response.Cookies.Append("AuthToken", result.Value.Token, cookieOptions);
            return Ok(result.Value);
        }

        if (result.Error.Code is "Auth.InvalidCredentials" or "Auth.AccountInactive")
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { code = result.Error.Code, message = result.Error.Description });
        }

        return BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}
