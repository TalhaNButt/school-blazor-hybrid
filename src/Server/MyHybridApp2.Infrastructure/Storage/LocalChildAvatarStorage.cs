using MyHybridApp2.Application.Abstractions;

namespace MyHybridApp2.Infrastructure.Storage;

public sealed class LocalChildAvatarStorage(string directoryPath) : IChildAvatarStorage
{
    private static readonly Dictionary<string, string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        };

    private readonly string _directoryPath = Path.GetFullPath(
        !string.IsNullOrWhiteSpace(directoryPath)
            ? directoryPath
            : throw new ArgumentException("A storage directory is required.", nameof(directoryPath)));

    public async Task<string> SaveAsync(
        byte[] image,
        string extension,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!SupportedExtensions.ContainsKey(extension))
        {
            throw new ArgumentException("The image extension is not supported.", nameof(extension));
        }

        Directory.CreateDirectory(_directoryPath);
        var storageKey = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var filePath = GetFilePath(storageKey);
        var temporaryPath = Path.Combine(_directoryPath, $".{Guid.NewGuid():N}.tmp");

        try
        {
            await File.WriteAllBytesAsync(temporaryPath, image, cancellationToken);
            File.Move(temporaryPath, filePath);
            return storageKey;
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public async Task<StoredChildAvatar?> OpenReadAsync(
        string storageKey,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filePath = GetFilePath(storageKey);
        try
        {
            var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            var contentType = SupportedExtensions[Path.GetExtension(storageKey)];
            return new StoredChildAvatar(stream, contentType);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filePath = GetFilePath(storageKey);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }

    private string GetFilePath(string storageKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);
        var extension = Path.GetExtension(storageKey);
        var fileId = Path.GetFileNameWithoutExtension(storageKey);
        if (!SupportedExtensions.ContainsKey(extension)
            || !Guid.TryParseExact(fileId, "N", out _)
            || !string.Equals(Path.GetFileName(storageKey), storageKey, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The child avatar storage key is invalid.");
        }

        return Path.Combine(_directoryPath, storageKey);
    }
}
