namespace AssetManagement.Presentation.Endpoints;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AssetManagement.Application.Features.GetAssets;
using AssetManagement.Application.Features.RegisterAsset;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v1/assets")]
public sealed class RegisterAssetEndpoint : ControllerBase
{
    private readonly ISender _sender;

    public RegisterAssetEndpoint(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AssetDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var assets = await _sender.Send(new GetAssetsQuery(), cancellationToken);
        return Ok(assets);
    }

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterAssetCommand command, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { assetId = result.Value, status = "Active" })
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}
