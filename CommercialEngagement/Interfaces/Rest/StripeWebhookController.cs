using System.Text.Json;
using Cortex.Mediator;
using Microsoft.AspNetCore.Mvc;
using Molinex.Platform.CommercialEngagement.Application.Internal.OutboundServices;
using Molinex.Platform.CommercialEngagement.Domain.Model.Commands;

namespace Molinex.Platform.CommercialEngagement.Interfaces.Rest;

[ApiController]
[Route("api/v1/stripe/webhook")]
[Tags("Stripe sandbox")]
public class StripeWebhookController(ISubscriptionCheckout stripe, IMediator mediator) : ControllerBase
{
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken,
        [FromHeader(Name = "Accept-Language")] string? acceptLanguage = null)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        if (!stripe.Verify(body, Request.Headers["Stripe-Signature"].ToString()))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid Stripe signature." });

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (!IsSandboxEvent(root) || !TryEventTime(root, out var occurredAt) ||
                !root.TryGetProperty("type", out var typeElement) || typeElement.ValueKind != JsonValueKind.String ||
                !TryObject(root, out var dataObject))
                return InvalidPayload();

            var type = typeElement.GetString();
            switch (type)
            {
                case "checkout.session.completed":
                case "checkout.session.async_payment_succeeded":
                    await ConfirmCheckout(dataObject, occurredAt, cancellationToken);
                    break;
                case "checkout.session.async_payment_failed":
                    await FailCheckout(dataObject, CheckoutFailureReason.PaymentFailed, occurredAt,
                        cancellationToken);
                    break;
                case "checkout.session.expired":
                    await FailCheckout(dataObject, CheckoutFailureReason.Expired, occurredAt, cancellationToken);
                    break;
                case "invoice.paid":
                case "invoice.payment_failed":
                case "customer.subscription.updated":
                case "customer.subscription.deleted":
                    await ReconcileSubscription(type, dataObject, occurredAt, cancellationToken);
                    break;
            }

            return Ok();
        }
        catch (JsonException)
        {
            return InvalidPayload();
        }
    }

    private async Task ConfirmCheckout(JsonElement dataObject, DateTime occurredAt,
        CancellationToken cancellationToken)
    {
        if (!TryString(dataObject, "payment_status", out var paymentStatus) || paymentStatus != "paid" ||
            !TryString(dataObject, "id", out var checkoutId) ||
            !TryString(dataObject, "subscription", out var subscriptionId))
            return;
        await mediator.SendCommandAsync<ConfirmPlanPaymentCommand, Result<bool>>(
            new ConfirmPlanPaymentCommand(checkoutId, subscriptionId, occurredAt), cancellationToken);
    }

    private async Task FailCheckout(JsonElement dataObject, CheckoutFailureReason reason, DateTime occurredAt,
        CancellationToken cancellationToken)
    {
        if (!TryString(dataObject, "id", out var checkoutId)) return;
        await mediator.SendCommandAsync<FailPlanPaymentCommand, Result<bool>>(
            new FailPlanPaymentCommand(checkoutId, reason, occurredAt), cancellationToken);
    }

    private async Task ReconcileSubscription(string eventType, JsonElement dataObject, DateTime occurredAt,
        CancellationToken cancellationToken)
    {
        var subscriptionId = eventType.StartsWith("customer.subscription", StringComparison.Ordinal)
            ? TryString(dataObject, "id", out var directId) ? directId : null
            : FindInvoiceSubscription(dataObject);
        if (string.IsNullOrWhiteSpace(subscriptionId)) return;

        string? statusHint = null;
        if (eventType == "customer.subscription.deleted") statusHint = "canceled";
        else if (eventType == "customer.subscription.updated" &&
                 TryString(dataObject, "status", out var status)) statusHint = status;

        await mediator.SendCommandAsync<ReconcileSubscriptionCommand, Result<bool>>(
            new ReconcileSubscriptionCommand(subscriptionId, statusHint, occurredAt), cancellationToken);
    }

    private static string? FindInvoiceSubscription(JsonElement invoice)
    {
        if (TryString(invoice, "subscription", out var direct)) return direct;
        if (!invoice.TryGetProperty("parent", out var parent) || parent.ValueKind != JsonValueKind.Object ||
            !parent.TryGetProperty("subscription_details", out var details) ||
            details.ValueKind != JsonValueKind.Object)
            return null;
        return TryString(details, "subscription", out var nested) ? nested : null;
    }

    private static bool IsSandboxEvent(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object &&
        TryString(root, "object", out var objectType) && objectType == "event" &&
        root.TryGetProperty("livemode", out var liveMode) && liveMode.ValueKind == JsonValueKind.False;

    private static bool TryEventTime(JsonElement root, out DateTime occurredAt)
    {
        occurredAt = default;
        if (!root.TryGetProperty("created", out var created) || !created.TryGetInt64(out var seconds)) return false;
        try
        {
            occurredAt = DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static bool TryObject(JsonElement root, out JsonElement dataObject)
    {
        dataObject = default;
        return root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object &&
               data.TryGetProperty("object", out dataObject) && dataObject.ValueKind == JsonValueKind.Object;
    }

    private static bool TryString(JsonElement element, string property, out string value)
    {
        value = string.Empty;
        if (!element.TryGetProperty(property, out var candidate) || candidate.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(candidate.GetString()))
            return false;
        value = candidate.GetString()!;
        return true;
    }

    private BadRequestObjectResult InvalidPayload() =>
        BadRequest(new ProblemDetails { Status = 400, Title = "Invalid Stripe sandbox event." });
}
