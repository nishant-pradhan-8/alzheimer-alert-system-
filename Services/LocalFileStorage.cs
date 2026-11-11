using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace alzheimer_alert_system.Services;

public class LocalFileStorage : IFileStorage
{
    private const long MaxBytes = 2 * 1024 * 1024;
    private const string UrlPrefix = "/uploads/";

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private static readonly HashSet<string> AllowedContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg",
            "image/png",
            "image/webp"
        };

    private readonly IWebHostEnvironment _env;

    static LocalFileStorage()
    {
        Debug.Assert(Validate(1, "image/gif", "x.gif") is not null);
        Debug.Assert(Validate(3_000_000, "image/jpeg", "x.jpg") is not null);
        Debug.Assert(Validate(100, "image/jpeg", "x.jpg") is null);
        Debug.Assert(NormalizeKey("patients/abc.jpg") == "patients/abc.jpg");
        Debug.Assert(NormalizeKey("/uploads/patients/abc.jpg") is null);
        Debug.Assert(NormalizeKey("https://bucket/patients/abc.jpg") is null);
    }

    public LocalFileStorage(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<FileSaveResult> SaveAsync(IFormFile file, string category)
    {
        var error = Validate(file.Length, file.ContentType, file.FileName);
        if (error is not null)
        {
            return new FileSaveResult(false, Error: error);
        }

        var safeCategory = SanitizeCategory(category);
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension == ".jpeg")
        {
            extension = ".jpg";
        }

        var relativeDir = Path.Combine("uploads", safeCategory);
        var absoluteDir = Path.Combine(_env.WebRootPath, relativeDir);
        Directory.CreateDirectory(absoluteDir);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var absolutePath = Path.Combine(absoluteDir, fileName);

        await using (var stream = File.Create(absolutePath))
        {
            await file.CopyToAsync(stream);
        }

        return new FileSaveResult(true, $"{safeCategory}/{fileName}");
    }

    public string? GetReadableUrl(string? storedKey)
    {
        var key = NormalizeKey(storedKey);
        return key is null ? null : $"{UrlPrefix}{key}";
    }

    public Task DeleteIfLocalAsync(string? storedKey)
    {
        var key = NormalizeKey(storedKey);
        if (key is null)
        {
            return Task.CompletedTask;
        }

        var relative = Path.Combine("uploads", key.Replace('/', Path.DirectorySeparatorChar));
        var absolutePath = Path.GetFullPath(Path.Combine(_env.WebRootPath, relative));
        var uploadsRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads"));

        if (!absolutePath.StartsWith(uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(absolutePath, uploadsRoot, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        if (File.Exists(absolutePath))
        {
            File.Delete(absolutePath);
        }

        return Task.CompletedTask;
    }

    // Accepts only category/file keys (e.g. patients/{guid}.jpg).
    internal static string? NormalizeKey(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored) ||
            stored.Contains("://", StringComparison.Ordinal) ||
            stored.StartsWith('/') ||
            stored.Contains("..", StringComparison.Ordinal) ||
            stored.Contains('?', StringComparison.Ordinal) ||
            stored.Count(c => c == '/') != 1)
        {
            return null;
        }

        return stored;
    }

    internal static string? Validate(long length, string? contentType, string? fileName)
    {
        if (length <= 0)
        {
            return "Choose a photo file to upload.";
        }

        if (length > MaxBytes)
        {
            return "Photo must be 2 MB or smaller.";
        }

        var extension = Path.GetExtension(fileName ?? string.Empty);
        if (!AllowedExtensions.Contains(extension))
        {
            return "Photo must be a JPG, PNG, or WebP image.";
        }

        if (string.IsNullOrWhiteSpace(contentType) || !AllowedContentTypes.Contains(contentType))
        {
            return "Photo must be a JPG, PNG, or WebP image.";
        }

        return null;
    }

    private static string SanitizeCategory(string category)
    {
        if (string.IsNullOrWhiteSpace(category) ||
            category.Any(c => !(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c))))
        {
            throw new ArgumentException("Invalid upload category.", nameof(category));
        }

        return category;
    }
}
