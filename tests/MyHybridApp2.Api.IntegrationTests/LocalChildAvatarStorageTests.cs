using MyHybridApp2.Infrastructure.Storage;

namespace MyHybridApp2.Api.IntegrationTests;

public sealed class LocalChildAvatarStorageTests
{
    [Fact]
    public async Task SaveOpenAndDelete_UsesGeneratedFileKeysInConfiguredDirectory()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"myhybridapp2-avatar-storage-test-{Guid.NewGuid():N}");

        try
        {
            var storage = new LocalChildAvatarStorage(directory);
            var image = new byte[] { 1, 2, 3 };
            var storageKey = await storage.SaveAsync(image, ".png", TestContext.Current.CancellationToken);

            var storedAvatar = await storage.OpenReadAsync(storageKey, TestContext.Current.CancellationToken);
            Assert.NotNull(storedAvatar);
            Assert.Equal("image/png", storedAvatar.ContentType);
            using (storedAvatar.Content)
            using (var buffer = new MemoryStream())
            {
                await storedAvatar.Content.CopyToAsync(buffer, TestContext.Current.CancellationToken);
                Assert.Equal(image, buffer.ToArray());
            }

            await storage.DeleteAsync(storageKey, TestContext.Current.CancellationToken);
            Assert.Null(await storage.OpenReadAsync(storageKey, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => storage.OpenReadAsync("../outside.png", TestContext.Current.CancellationToken));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
