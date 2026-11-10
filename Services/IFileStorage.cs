using Microsoft.AspNetCore.Http;

namespace alzheimer_alert_system.Services;

public record FileSaveResult(bool Succeeded, string? Url = null, string? Error = null);

public interface IFileStorage
{
    Task<FileSaveResult> SaveAsync(IFormFile file, string category);

    Task DeleteIfLocalAsync(string? url);
}
