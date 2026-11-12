using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

namespace alzheimer_alert_system.Services;

public sealed class SightingServiceHttpClient : ISightingSubmitter
{
    private readonly HttpClient _http;
    private readonly ILogger<SightingServiceHttpClient> _logger;

    static SightingServiceHttpClient()
    {
        Debug.Assert(TryReadString("""{"messageId":"abc"}""", "messageId") == "abc");
        Debug.Assert(TryReadString("""{"error":"bad"}""", "error") == "bad");
    }

    public SightingServiceHttpClient(HttpClient http, ILogger<SightingServiceHttpClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<SightingEnqueueResult> EnqueueAsync(
        SightingEnqueueRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync(
                "sightings",
                new
                {
                    caseId = request.CaseId,
                    reporterId = request.ReporterId,
                    province = request.Province,
                    district = request.District,
                    municipality = request.Municipality,
                    location = request.Location,
                    description = request.Description,
                    photoUrl = request.PhotoUrl,
                    seenAt = request.SeenAtUtc.ToUniversalTime().ToString("o"),
                    createdBy = request.CreatedBy
                },
                cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var error = TryReadString(body, "error") ?? body;
                _logger.LogWarning(
                    "Sighting enqueue failed for case {CaseId} ({Status}): {Body}",
                    request.CaseId,
                    (int)response.StatusCode,
                    body);
                return new SightingEnqueueResult(
                    false,
                    string.IsNullOrWhiteSpace(error)
                        ? "Could not queue sighting. Try again."
                        : error);
            }

            _logger.LogInformation(
                "Sighting queued for case {CaseId}: messageId={MessageId}",
                request.CaseId,
                TryReadString(body, "messageId") ?? "ok");

            // shortcut: async SQS lag is hidden from users; upgrade if you add status polling
            return new SightingEnqueueResult(
                true,
                "Thank you. Your sighting was submitted and will appear shortly as unverified for review.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Sighting enqueue failed for case {CaseId}", request.CaseId);
            return new SightingEnqueueResult(false, "Could not queue sighting. Try again.");
        }
    }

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
}
