using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Syrinxia.Contracts;

namespace Syrinxia.Api.Infrastructure;

public interface IS3PresignService
{
    Task<string> PresignGetAsync(string bucket, string key, TimeSpan ttl);
}

public sealed class S3PresignService(
    [FromKeyedServices("presign")] IAmazonS3 s3,
    IOptions<S3Options> s3Options) : IS3PresignService
{
    public async Task<string> PresignGetAsync(string bucket, string key, TimeSpan ttl)
    {
        var url = await s3.GetPreSignedURLAsync(new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key = key,
            Expires = DateTime.UtcNow.Add(ttl),
            Verb = HttpVerb.GET
        });

        // The .NET SDK forces https:// when UseSignatureVersion4 = true, ignoring UseHttp.
        // The scheme is not part of the SigV4 canonical request, so correcting it is safe.
        return FixScheme(url, s3Options.Value.PublicEndpoint);
    }

    private static string FixScheme(string url, string publicEndpoint)
    {
        if (string.IsNullOrEmpty(publicEndpoint)) return url;

        var expectedScheme = publicEndpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? "https" : "http";
        var actualScheme = url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? "https" : "http";

        return actualScheme == expectedScheme ? url : expectedScheme + url[actualScheme.Length..];
    }
}
