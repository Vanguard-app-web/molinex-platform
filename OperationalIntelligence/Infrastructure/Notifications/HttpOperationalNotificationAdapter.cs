using System.Net.Http.Json;
using Molinex.Platform.OperationalIntelligence.Application.OutboundServices;

namespace Molinex.Platform.OperationalIntelligence.Infrastructure.Notifications;

/// <summary>Sends explicitly simulated alerts. A failed delivery remains eligible for retry.</summary>
public class HttpOperationalNotificationAdapter(HttpClient client, IConfiguration configuration)
    : IOperationalNotificationAdapter
{
    public async Task<bool> Send(long id, long millId, string message, CancellationToken cancellationToken)
    {
        var url = configuration["Notifications:Url"];
        var token = configuration["Notifications:Token"];
        if (!Uri.TryCreate(url, UriKind.Absolute, out var destination)
            || destination.Scheme is not ("http" or "https") || string.IsNullOrWhiteSpace(token))
            return false;

        using var request = new HttpRequestMessage(HttpMethod.Post, destination)
        {
            Content = JsonContent.Create(new { alertId = id, millId, message, simulation = true })
        };
        request.Headers.Add("X-Notification-Token", token);
        request.Headers.Add("Idempotency-Key", $"molinex-web-alert-{id}");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using var response = await client.SendAsync(request, timeout.Token);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException) { return false; }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return false; }
    }
}
