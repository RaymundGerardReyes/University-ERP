namespace Finance.Application.Abstractions;

public class PaymentGatewayOptions
{
    public string SecretKey { get; set; } = string.Empty;
    public string InternalBffKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string WebhookUrl { get; set; } = string.Empty;
    public string SuccessUrl { get; set; } = string.Empty;
    public string CancelUrl { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string CheckoutBaseUrl { get; set; } = string.Empty;
    public string SourceAccountId { get; set; } = string.Empty;
}
