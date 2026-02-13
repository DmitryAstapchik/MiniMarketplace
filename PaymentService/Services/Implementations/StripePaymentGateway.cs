using Microsoft.Extensions.Options;
using PaymentService.Configuration;
using PaymentService.Services.Interfaces;
using Polly;
using Polly.CircuitBreaker;
using System.Net.Http.Headers;
using System.Text.Json;

namespace PaymentService.Services.Implementations;

public class StripePaymentGateway : IPaymentGateway
{
    private readonly HttpClient _httpClient;
    private readonly IAsyncPolicy<HttpResponseMessage> _policy;
    private readonly PaymentGatewaySettings _settings;
    private readonly ILogger<StripePaymentGateway> _logger;
    private const string StripeApiUrl = "https://api.stripe.com/v1";

    public StripePaymentGateway(
        HttpClient httpClient,
        IAsyncPolicy<HttpResponseMessage> policy,
        IOptions<PaymentGatewaySettings> settings,
        ILogger<StripePaymentGateway> logger)
    {
        _httpClient = httpClient;
        _policy = policy;
        _settings = settings.Value;
        _logger = logger;

        // Configure HttpClient
        _httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
    }

    /// <summary>
    /// Charges a payment amount using Stripe API with Polly resilience policies.
    /// Policies include: Retry, Circuit Breaker, and Timeout.
    /// </summary>
    public async Task<(bool success, string transactionId)> ChargeAsync(
        decimal amount, 
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Starting Stripe charge for amount: {Amount}", amount);

            // Prepare request body (form-encoded)
            var content = new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("amount", ((long)(amount * 100)).ToString()), // Convert to cents
                new KeyValuePair<string, string>("currency", "usd"),
                new KeyValuePair<string, string>("source", "tok_visa"), // Test token
                new KeyValuePair<string, string>("description", "MiniMarketplace Payment")
            ]);

            // Execute API call with Polly resilience policies
            var response = await _policy.ExecuteAsync(async (ct) =>
                await _httpClient.PostAsync(
                    $"{StripeApiUrl}/charges",
                    content,
                    ct),
                cancellationToken);

            // Handle response
            if (response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
                var charge = JsonSerializer.Deserialize<JsonElement>(responseBody);

                if (charge.TryGetProperty("id", out var chargeId))
                {
                    var txId = chargeId.GetString();
                    _logger.LogInformation("Stripe charge successful. Transaction ID: {TransactionId}", txId);
                    return (true, txId ?? Guid.NewGuid().ToString());
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Stripe API error: {StatusCode} - {ErrorContent}", response.StatusCode, errorContent);
                return (false, string.Empty);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError("HTTP request failed after retries: {Message}", ex.Message);
            return (false, string.Empty);
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogError("Request timeout or cancelled: {Message}", ex.Message);
            return (false, string.Empty);
        }
        catch (BrokenCircuitException ex)
        {
            _logger.LogError("Circuit breaker is open - Stripe API is unavailable: {Message}", ex.Message);
            return (false, string.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError("Unexpected error during Stripe charge: {Message}", ex.Message);
            return (false, string.Empty);
        }

        return (false, string.Empty);
    }
}
