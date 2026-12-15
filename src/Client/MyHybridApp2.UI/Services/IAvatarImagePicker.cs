namespace MyHybridApp2.UI.Services;

public sealed record SelectedAvatarImage(Stream Content, string ContentType);

public interface IAvatarImagePicker
{
    Task<SelectedAvatarImage?> PickImageAsync();
    Task ShowErrorAsync(string title, string message);
}
