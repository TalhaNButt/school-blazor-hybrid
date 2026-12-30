namespace MyHybridApp2.UI.Services;

internal static class AvatarImageRules
{
    public const long MaxSizeBytes = 2 * 1024 * 1024;

    public static bool IsSupportedContentType(string contentType) =>
        contentType.Equals("image/png", StringComparison.OrdinalIgnoreCase)
        || contentType.Equals("image/jpeg", StringComparison.OrdinalIgnoreCase)
        || contentType.Equals("image/webp", StringComparison.OrdinalIgnoreCase);
}
