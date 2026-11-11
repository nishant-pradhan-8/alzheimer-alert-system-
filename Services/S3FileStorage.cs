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
    private readonly ILogger<S3FileStorage> _logger;

    public S3FileStorage(IConfiguration configuration, ILogger<S3FileStorage> logger)
    {
        var aws = configuration.GetSection("AWS");
        _bucket = aws["BucketName"]
            ?? throw new InvalidOperationException("AWS:BucketName is not configured.");
        var regionName = aws["Region"]
            ?? throw new InvalidOperationException("AWS:Region is not configured.");
        var region = RegionEndpoint.GetBySystemName(regionName);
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

        return new FileSaveResult(true, key);
    }

    public string? GetReadableUrl(string? storedKey)
    {
        var key = LocalFileStorage.NormalizeKey(storedKey);
        if (key is null)
        {
            return null;
        }

        // shortcut: 15 min; enough for a page view. Re-sign on each render.
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucket,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(15)
        };
        return _s3.GetPreSignedURL(request);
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
