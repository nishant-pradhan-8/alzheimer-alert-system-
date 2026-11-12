using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

namespace alzheimer_alert_system.Services;

public sealed class AlertServiceHttpClient : IAlertNotifier
{
    private readonly HttpClient _http;
    private readonly ILogger<AlertServiceHttpClient> _logger;

    static AlertServiceHttpClient()
    {
        Debug.Assert(TryReadStatus("""{"status":"confirmed"}""") == "confirmed");
        Debug.Assert(TryReadInt("""{"sent":2}""", "sent") == 2);
        Debug.Assert(TryReadError("""{"error":"bad"}""") == "bad");
    }

    public AlertServiceHttpClient(HttpClient http, ILogger<AlertServiceHttpClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task SubscribeAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        try
        {
            using var response = await _http.PostAsJsonAsync(
                "subscriptions",
                new { email = email.Trim() },
                cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Alert subscribe failed for {Email} ({Status}): {Body}",
                    email,
                    (int)response.StatusCode,
                    body);
                return;
            }

            _logger.LogInformation(
                "Alert subscribe for {Email}: {Status}",
                email,
                TryReadStatus(body) ?? "ok");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Alert subscribe failed for {Email}", email);
        }
    }

    public async Task NotifyAsync(
        IReadOnlyList<AlertNotifyItem> items,
        CancellationToken cancellationToken = default)
    {
        if (items.Count == 0)
        {
            return;
        }

        try
        {
            using var response = await _http.PostAsJsonAsync(
                "alerts",
                new
                {
                    items = items.Select(i => new
                    {
                        email = i.Email,
                        subject = i.Subject,
                        message = i.Message
                    })
                },
                cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Alert notify failed ({Status}): {Body}",
                    (int)response.StatusCode,
                    body);
                return;
            }

            _logger.LogInformation(
                "Alert notify sent={Sent} pendingConfirmation={Pending}",
                TryReadInt(body, "sent") ?? 0,
                TryReadInt(body, "pendingConfirmation") ?? 0);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Alert notify failed for {Count} item(s)", items.Count);
        }
    }

    private static string? TryReadError(string json) => TryReadString(json, "error");

    private static string? TryReadStatus(string json) => TryReadString(json, "status");

    private static string? TryReadString(string json, string name)
    {
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            return doc.RootElement.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String
                ? prop.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static int? TryReadInt(string json, string name)
    {
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            if (!doc.RootElement.TryGetProperty(name, out var prop))
            {
                return null;
            }

            return prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var n) ? n : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
