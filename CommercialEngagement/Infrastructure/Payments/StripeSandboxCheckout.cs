using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;
using Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;

namespace Molinex.Platform.CommercialEngagement.Infrastructure.Payments;

/// <summary>Stripe Checkout adapter restricted to test-mode credentials and responses.</summary>
public sealed class StripeSandboxCheckout(
    HttpClient client,
    IConfiguration configuration,
    TimeProvider timeProvider) : ISubscriptionCheckout
{
    private const string StripeApi = "https://api.stripe.com/v1/";
    private static readonly TimeSpan SignatureTolerance = TimeSpan.FromMinutes(5);

    public async Task<CheckoutResult> Create(Guid purchaseId, string email, string planCode,
        CancellationToken cancellationToken)
    {
        var plan = PlanDefinition.Find(planCode)
                   ?? throw new InvalidOperationException("The selected plan does not exist.");
        var frontendUrl = (configuration["Frontend:Url"] ?? "http://127.0.0.1:5173").TrimEnd('/');
        var fields = new Dictionary<string, string>
        {
            ["mode"] = "subscription",
            ["customer_email"] = email,
            ["client_reference_id"] = purchaseId.ToString(),
            ["metadata[purchase_id]"] = purchaseId.ToString(),
            ["line_items[0][price_data][currency]"] = plan.Currency.ToLowerInvariant(),
            ["line_items[0][price_data][unit_amount]"] = decimal.Round(plan.Amount * 100m, 0)
                .ToString(CultureInfo.InvariantCulture),
            ["line_items[0][price_data][recurring][interval]"] = "month",
            ["line_items[0][price_data][product_data][name]"] = $"Molinex {plan.Name}",
            ["line_items[0][quantity]"] = "1",
            ["success_url"] = $"{frontendUrl}/purchase/return?purchase={purchaseId}",
            ["cancel_url"] = $"{frontendUrl}/purchase/return?cancelled=1&purchase={purchaseId}"
        };

        using var request = CreateRequest(HttpMethod.Post, "checkout/sessions");
        request.Headers.Add("Idempotency-Key", purchaseId.ToString());
        request.Content = new FormUrlEncodedContent(fields);
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException("Stripe sandbox checkout could not be created.");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var root = document.RootElement;
        RequireTestMode(root);
        var id = RequiredString(root, "id");
        var url = RequiredString(root, "url");
        return new CheckoutResult(id, url);
    }

    public async Task<DateTime> SubscriptionEnd(string subscriptionId, CancellationToken cancellationToken)
    {
        var subscription = await SubscriptionStatus(subscriptionId, cancellationToken);
        return subscription.CurrentPeriodEnd
               ?? throw new InvalidOperationException("Stripe sandbox returned no subscription period.");
    }

    public async Task<SubscriptionSnapshot> SubscriptionStatus(string subscriptionId,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Get,
            $"subscriptions/{Uri.EscapeDataString(subscriptionId)}");
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException("Stripe sandbox subscription could not be read.");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var root = document.RootElement;
        RequireTestMode(root);
        var id = RequiredString(root, "id");
        var status = RequiredString(root, "status");
        var seconds = TryReadInt64(root, "current_period_end")
                      ?? ReadNestedPeriodEnd(root);
        if (!seconds.HasValue) return new SubscriptionSnapshot(id, status, null);
        try
        {
            return new SubscriptionSnapshot(id, status, DateTimeOffset.FromUnixTimeSeconds(seconds.Value).UtcDateTime);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidOperationException("Stripe sandbox returned an invalid subscription period.", exception);
        }
    }

    public bool Verify(string body, string signature)
    {
        var secret = configuration["Stripe:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret) || !secret.StartsWith("whsec_", StringComparison.Ordinal))
            return false;

        var parts = signature.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var timestampText = parts.FirstOrDefault(part => part.StartsWith("t=", StringComparison.Ordinal))?[2..];
        if (!long.TryParse(timestampText, NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp))
            return false;

        var now = timeProvider.GetUtcNow().ToUnixTimeSeconds();
        var tolerance = (long)SignatureTolerance.TotalSeconds;
        if (timestamp < now - tolerance || timestamp > now + tolerance) return false;

        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes($"{timestampText}.{body}"));
        foreach (var candidate in parts.Where(part => part.StartsWith("v1=", StringComparison.Ordinal)))
        {
            try
            {
                if (CryptographicOperations.FixedTimeEquals(Convert.FromHexString(candidate[3..]), expected))
                    return true;
            }
            catch (FormatException)
            {
                // Malformed signatures are authentication failures, not server errors.
            }
        }

        return false;
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string relativeUrl)
    {
        var key = configuration["Stripe:SecretKey"]?.Trim();
        if (string.IsNullOrWhiteSpace(key) ||
            !(key.StartsWith("sk_test_", StringComparison.Ordinal) ||
              key.StartsWith("rk_test_", StringComparison.Ordinal) ||
              key.StartsWith("rkcs_test_", StringComparison.Ordinal)))
            throw new InvalidOperationException("Stripe sandbox is not configured.");

        var request = new HttpRequestMessage(method, StripeApi + relativeUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        return request;
    }

    private static void RequireTestMode(JsonElement root)
    {
        if (!root.TryGetProperty("livemode", out var liveMode) || liveMode.ValueKind != JsonValueKind.False)
            throw new InvalidOperationException("Stripe returned an object outside sandbox mode.");
    }

    private static string RequiredString(JsonElement root, string property)
    {
        if (root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(value.GetString()))
            return value.GetString()!;
        throw new InvalidOperationException($"Stripe sandbox returned no {property}.");
    }

    private static long? TryReadInt64(JsonElement root, string property) =>
        root.TryGetProperty(property, out var value) && value.TryGetInt64(out var result) ? result : null;

    private static long? ReadNestedPeriodEnd(JsonElement root)
    {
        if (!root.TryGetProperty("items", out var items) ||
            !items.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Array || data.GetArrayLength() == 0)
            return null;
        return TryReadInt64(data[0], "current_period_end");
    }
}
