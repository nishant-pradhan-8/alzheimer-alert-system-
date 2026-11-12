using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace alzheimer_alert_system.Services;

public sealed class PhotoServiceFileStorage : IFileStorage
{
    private readonly HttpClient _http;
    private readonly ILogger<PhotoServiceFileStorage> _logger;

    static PhotoServiceFileStorage()
    {
        Debug.Assert(TryReadError("""{"error":"bad"}""") == "bad");
        Debug.Assert(TryReadError("{}") is null);
        Debug.Assert(TryReadKey("""{"key":"patients/abc.jpg"}""") == "patients/abc.jpg");
        Debug.Assert(TryReadUrl("""{"url":"https://example/x"}""") == "https://example/x");
    }

    public PhotoServiceFileStorage(HttpClient http, ILogger<PhotoServiceFileStorage> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<FileSaveResult> SaveAsync(IFormFile file, string category)
    {
        var error = LocalFileStorage.Validate(file.Length, file.ContentType, file.FileName);
        if (error is not null)
        {
            return new FileSaveResult(false, Error: error);
        }

        if (string.IsNullOrWhiteSpace(category) ||
            category.Any(c => !(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c))))
        {
            throw new ArgumentException("Invalid upload category.", nameof(category));
        }

        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        var contentBase64 = Convert.ToBase64String(ms.ToArray());

        using var response = await _http.PostAsJsonAsync("photos", new
        {
            category,
            contentType = file.ContentType,
            fileName = file.FileName,
            contentBase64
        });

        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            return new FileSaveResult(false, Error: TryReadError(body) ?? "Photo upload failed. Try again.");
        }

        var key = TryReadKey(body);
        if (key is null || LocalFileStorage.NormalizeKey(key) is null)
        {
            _logger.LogError("Photo service returned an invalid key payload.");
            return new FileSaveResult(false, Error: "Photo upload failed. Try again.");
        }

        return new FileSaveResult(true, key);
    }

    public string? GetReadableUrl(string? storedKey)
    {
        var key = LocalFileStorage.NormalizeKey(storedKey);
        if (key is null)
        {
            return null;
        }

        // shortcut: sync HTTP so _Photo.cshtml stays sync; upgrade to async GetReadableUrl if pages grow many photos
        try
        {
            using var response = _http
                .GetAsync($"photos/url?key={Uri.EscapeDataString(key)}")
                .GetAwaiter()
                .GetResult();
            var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Photo URL request failed ({Status}): {Body}", (int)response.StatusCode, body);
                return null;
            }

            return TryReadUrl(body);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Photo URL request failed for {Key}", key);
            return null;
        }
    }

    public async Task DeleteIfLocalAsync(string? storedKey)
    {
        var key = LocalFileStorage.NormalizeKey(storedKey);
        if (key is null)
        {
            return;
        }

        try
        {
            using var response = await _http.DeleteAsync($"photos?key={Uri.EscapeDataString(key)}");
            if (response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.OK or HttpStatusCode.NotFound)
            {
                return;
            }

            var body = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Photo delete failed ({Status}): {Body}", (int)response.StatusCode, body);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Photo delete failed for {Key}", key);
        }
    }

    private static string? TryReadError(string json) => TryReadProperty(json, "error");

    private static string? TryReadKey(string json) => TryReadProperty(json, "key");

    private static string? TryReadUrl(string json) => TryReadProperty(json, "url");

    private static string? TryReadProperty(string json, string name)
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
