namespace MyHybridApp2.Api.Infrastructure;

internal static class AvatarImageValidator
{
    public const int MaxSizeBytes = 2 * 1024 * 1024;

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly HashSet<string> SupportedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/webp"
    };

    public static bool IsSupportedContentType(string? contentType) =>
        contentType is not null && SupportedContentTypes.Contains(contentType);

    public static string GetExtension(string contentType) =>
        contentType.ToLowerInvariant() switch
        {
            "image/png" => ".png",
            "image/jpeg" => ".jpg",
            "image/webp" => ".webp",
            _ => throw new ArgumentException("The image type is not supported.", nameof(contentType))
        };

    public static bool MatchesImageSignature(byte[] image, string contentType) =>
        contentType.ToLowerInvariant() switch
        {
            "image/png" => image.AsSpan().StartsWith(PngSignature),
            "image/jpeg" => image.AsSpan().StartsWith(JpegSignature),
            "image/webp" => image.Length >= 12
                && image.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                && image.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };

    public static async Task<byte[]?> ReadLimitedAsync(
        Stream stream,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int bytesRead;
        while ((bytesRead = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + bytesRead > MaxSizeBytes)
            {
                return null;
            }

            await buffer.WriteAsync(chunk.AsMemory(0, bytesRead), cancellationToken);
        }

        return buffer.ToArray();
    }
}
