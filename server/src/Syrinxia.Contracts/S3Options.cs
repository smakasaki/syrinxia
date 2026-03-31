namespace Syrinxia.Contracts;

public sealed class S3Options
{
    public const string SectionName = "S3";

    public string Endpoint { get; init; } = "http://localhost:3900";
    public string PublicEndpoint { get; init; } = string.Empty;
    public string Bucket { get; init; } = "syrinxia";
    public string Region { get; init; } = "us-east-1";
    public string AccessKey { get; init; } = string.Empty;
    public string SecretKey { get; init; } = string.Empty;
}
