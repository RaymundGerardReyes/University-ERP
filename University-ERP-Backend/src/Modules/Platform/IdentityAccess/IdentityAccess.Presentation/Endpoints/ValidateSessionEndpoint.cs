namespace IdentityAccess.Presentation.Endpoints;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/platform/identity")]
public class ValidateSessionEndpoint : ControllerBase
{
    private readonly IAuthorizationService _authorizationService;
    private readonly IAuthorizationPolicyProvider _policyProvider;

    public ValidateSessionEndpoint(
        IAuthorizationService authorizationService,
        IAuthorizationPolicyProvider policyProvider)
    {
        _authorizationService = authorizationService;
        _policyProvider = policyProvider;
    }

    [HttpGet("validate")]
    public async Task<IActionResult> Validate([FromHeader(Name = "X-Portal-Target")] string? portalTarget)
    {
        if (string.IsNullOrWhiteSpace(portalTarget))
        {
            return Ok();
        }

        var policyName = $"Portal.{portalTarget.Trim()}.Access";
        var policy = await _policyProvider.GetPolicyAsync(policyName);
        if (policy is null)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var result = await _authorizationService.AuthorizeAsync(User, null, policy);
        return result.Succeeded ? Ok() : StatusCode(StatusCodes.Status403Forbidden);
    }
}
