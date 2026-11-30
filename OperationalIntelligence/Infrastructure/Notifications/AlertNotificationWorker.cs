using Microsoft.EntityFrameworkCore;
using Molinex.Platform.OperationalIntelligence.Application.OutboundServices;
using Molinex.Platform.OperationalIntelligence.Domain.Model.Aggregates;
using Molinex.Platform.Shared.Application.Context;
using Molinex.Platform.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;

namespace Molinex.Platform.OperationalIntelligence.Infrastructure.Notifications;

/// <summary>Trusted background delivery across mills. Not reachable through an HTTP query endpoint.</summary>
public class AlertNotificationWorker(IServiceScopeFactory scopes, ILogger<AlertNotificationWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Deliver(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                logger.LogWarning("Operational notification delivery failed: {Type}", exception.GetType().Name);
            }

            try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }

    private async Task Deliver(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var currentMill = scope.ServiceProvider.GetRequiredService<ICurrentMillContextAccessor>();
        var adapter = scope.ServiceProvider.GetRequiredService<IOperationalNotificationAdapter>();
        if (db.Model.FindEntityType(typeof(OperationalAlert))?.FindProperty("MillId") is null)
            throw new InvalidOperationException("Configure shared tenant mappings before starting alert delivery.");

        var alerts = await db.Set<OperationalAlert>().IgnoreQueryFilters()
            .Where(alert => alert.NotificationStatus == "PENDING")
            .OrderBy(alert => alert.Id).Take(20).ToListAsync(cancellationToken);
        foreach (var alert in alerts)
        {
            var millId = db.Entry(alert).Property<long>("MillId").CurrentValue;
            if (millId <= 0) continue;
            if (!await adapter.Send(alert.Id, millId, alert.Message, cancellationToken)) continue;
            currentMill.Set(millId);
            alert.Delivered();
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
