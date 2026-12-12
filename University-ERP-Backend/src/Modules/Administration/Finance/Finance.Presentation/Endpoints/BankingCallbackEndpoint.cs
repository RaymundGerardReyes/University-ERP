namespace Finance.Presentation.Endpoints;

using Finance.Application.Abstractions;
using Finance.Application.Features.PaymentSessions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

[ApiController]
[Route("api/v1/finance/webhooks/banking")]
[Microsoft.AspNetCore.Authorization.AllowAnonymous]
public sealed class BankingCallbackEndpoint : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly ISender _sender;
    private readonly PaymentGatewayOptions _options;

    public BankingCallbackEndpoint(ISender sender, IOptions<PaymentGatewayOptions> options)
    {
        _sender = sender;
        _options = options.Value;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> HandleCallback(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync(cancellationToken);

        Request.Headers.TryGetValue("X-Bank-Signature", out var bankSignatureHeader);
        Request.Headers.TryGetValue("X-Bank-Timestamp", out var bankTimestampHeader);

        if (!PaymentWebhookEndpoint.VerifyNovaBankSignature(
                bankTimestampHeader.ToString(),
                rawBody,
                bankSignatureHeader.ToString(),
                _options.WebhookSecret))
        {
            return Unauthorized(new { code = "InvalidSignature", message = "Missing or invalid banking callback HMAC signature." });
        }

        BankingCallbackPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<BankingCallbackPayload>(rawBody, JsonOptions);
        }
        catch (JsonException)
        {
            return BadRequest(new { code = "InvalidPayload", message = "Malformed callback JSON payload." });
        }

        if (payload is null || string.IsNullOrWhiteSpace(payload.ReferenceId) || string.IsNullOrWhiteSpace(payload.BankReference))
        {
            return BadRequest(new { code = "InvalidPayload", message = "Missing required callback identifiers." });
        }

        var command = new ProcessBankingCallbackCommand(
            payload.ReferenceId,
            payload.BankReference,
            payload.Status,
            payload.Amount);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok()
            : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
    }
}

public class BankingCallbackPayload
{
    public string ReferenceId { get; set; } = string.Empty;
    public string BankReference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
