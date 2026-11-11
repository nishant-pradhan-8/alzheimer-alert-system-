using Microsoft.AspNetCore.Http;

namespace alzheimer_alert_system.Services;

// Url = durable storage key (e.g. patients/{guid}.jpg), not a browser URL
public record FileSaveResult(bool Succeeded, string? Url = null, string? Error = null);

public interface IFileStorage
{
    Task<FileSaveResult> SaveAsync(IFormFile file, string category);

    Task DeleteIfLocalAsync(string? url);

    // Turns stored key (category/file) into an <img>-ready URL
    string? GetReadableUrl(string? storedKey);
}
