namespace PaymentService.Configuration;

public class PaymentGatewaySettings
{
    public string Provider { get; set; } = "stripe"; // placeholder
    public string ApiKey { get; set; } = string.Empty;
}
