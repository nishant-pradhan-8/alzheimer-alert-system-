namespace alzheimer_alert_system.Services;

public record AlertNotifyItem(string Email, string Subject, string Message);

public interface IAlertNotifier
{
    Task SubscribeAsync(string email, CancellationToken cancellationToken = default);

    Task NotifyAsync(IReadOnlyList<AlertNotifyItem> items, CancellationToken cancellationToken = default);
}

/// <summary>Used when AlertService__BaseUrl is unset (local / no AWS).</summary>
public sealed class NoOpAlertNotifier : IAlertNotifier
{
    private readonly ILogger<NoOpAlertNotifier> _logger;

    public NoOpAlertNotifier(ILogger<NoOpAlertNotifier> logger)
    {
        _logger = logger;
    }

    public Task SubscribeAsync(string email, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Alert notifier skipped subscribe for {Email} (not configured).", email);
        return Task.CompletedTask;
    }

    public Task NotifyAsync(IReadOnlyList<AlertNotifyItem> items, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Alert notifier skipped {Count} item(s) (not configured).", items.Count);
        return Task.CompletedTask;
    }
}
