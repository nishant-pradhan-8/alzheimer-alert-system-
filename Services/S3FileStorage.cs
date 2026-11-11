using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace alzheimer_alert_system.Services;

public sealed class S3FileStorage : IFileStorage, IDisposable
{
    private readonly IAmazonS3 _s3;
    private readonly string _bucket;
    private readonly string _region;
    private readonly string _urlPrefix;
    private readonly ILogger<S3FileStorage> _logger;

    public S3FileStorage(IConfiguration configuration, ILogger<S3FileStorage> logger)
    {
        var aws = configuration.GetSection("AWS");
        _bucket = aws["BucketName"]
            ?? throw new InvalidOperationException("AWS:BucketName is not configured.");
        _region = aws["Region"]
            ?? throw new InvalidOperationException("AWS:Region is not configured.");
        var region = RegionEndpoint.GetBySystemName(_region);
        var accessKey = aws["AccessKey"];
        var secretKey = aws["SecretKey"];
        var sessionToken = aws["SessionToken"];

        // Local Learner Lab: keys in .env. Beanstalk: omit keys → instance role.
        if (!string.IsNullOrWhiteSpace(accessKey) && !string.IsNullOrWhiteSpace(secretKey))
        {
            AWSCredentials credentials = string.IsNullOrWhiteSpace(sessionToken)
                ? new BasicAWSCredentials(accessKey, secretKey)
                : new SessionAWSCredentials(accessKey, secretKey, sessionToken);
            _s3 = new AmazonS3Client(credentials, region);
        }
        else
        {
            _s3 = new AmazonS3Client(region);
        }

        _urlPrefix = $"https://{_bucket}.s3.{_region}.amazonaws.com/";
        _logger = logger;
    }

    public async Task<FileSaveResult> SaveAsync(IFormFile file, string category)
    {
        var error = LocalFileStorage.Validate(file.Length, file.ContentType, file.FileName);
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

        var key = $"{safeCategory}/{Guid.NewGuid():N}{extension}";

        try
        {
            await using var stream = file.OpenReadStream();
            var request = new PutObjectRequest
            {
                BucketName = _bucket,
                Key = key,
                InputStream = stream,
                ContentType = file.ContentType
            };
            await _s3.PutObjectAsync(request);
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogError(ex, "S3 upload failed for {Key}", key);
            return new FileSaveResult(false, Error: "Photo upload failed. Try again.");
        }

        return new FileSaveResult(true, $"{_urlPrefix}{key}");
    }

    public async Task DeleteIfLocalAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !url.StartsWith(_urlPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var key = url[_urlPrefix.Length..];
        if (string.IsNullOrWhiteSpace(key) || key.Contains("..", StringComparison.Ordinal))
        {
            return;
        }

        try
        {
            await _s3.DeleteObjectAsync(_bucket, key);
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogWarning(ex, "S3 delete failed for {Key}", key);
        }
    }

    public void Dispose() => _s3.Dispose();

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
