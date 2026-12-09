using Microsoft.Maui.ApplicationModel;
using MyHybridApp2.UI.Services;

namespace MyHybridApp2.Services;

public sealed class MauiAvatarImagePicker : IAvatarImagePicker
{
    private const string CameraOption = "Take photo";
    private const string PhotosOption = "Choose from photos";
    private const string FilesOption = "Browse files";
    private const string CancelOption = "Cancel";

    public async Task<SelectedAvatarImage?> PickImageAsync()
    {
        var page = GetCurrentPage();
        var option = await MainThread.InvokeOnMainThreadAsync(
            () => page.DisplayActionSheetAsync("Choose a profile photo", CancelOption, null,
                CameraOption, PhotosOption, FilesOption));

        if (option == CancelOption || string.IsNullOrWhiteSpace(option))
        {
            return null;
        }

        try
        {
            FileResult? file = option switch
            {
                CameraOption when !MediaPicker.Default.IsCaptureSupported =>
                    throw new InvalidOperationException("Camera capture is not available on this device."),
                CameraOption => await MainThread.InvokeOnMainThreadAsync(
                    () => MediaPicker.Default.CapturePhotoAsync()),
                PhotosOption => await PickPhotoAsync(),
                FilesOption => await MainThread.InvokeOnMainThreadAsync(
                    () => FilePicker.Default.PickAsync(new PickOptions
                    {
                        PickerTitle = "Select a profile photo",
                        FileTypes = FilePickerFileType.Images
                    })),
                _ => null
            };

            if (file is null)
            {
                return null;
            }

            var contentType = GetContentType(file);
            var stream = await file.OpenReadAsync();
            if (stream.CanSeek && stream.Length > ApiUserAvatarService.MaxAvatarSizeBytes)
            {
                await stream.DisposeAsync();
                throw new InvalidOperationException("The selected photo must be 2 MB or smaller.");
            }

            return new SelectedAvatarImage(stream, contentType);
        }
        catch (PermissionException exception)
        {
            throw new InvalidOperationException(
                "Camera or photo library access was denied. Allow access in device settings and try again.",
                exception);
        }
        catch (FeatureNotSupportedException exception)
        {
            throw new InvalidOperationException("This image source is not supported on this device.", exception);
        }
    }

    public Task ShowErrorAsync(string title, string message)
    {
        var page = GetCurrentPage();
        return MainThread.InvokeOnMainThreadAsync(() => page.DisplayAlertAsync(title, message, "OK"));
    }

    private static async Task<FileResult?> PickPhotoAsync()
    {
        var photos = await MainThread.InvokeOnMainThreadAsync(
            () => MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 }));
        return photos.Count == 0 ? null : photos[0];
    }

    private static Page GetCurrentPage()
    {
        var windows = Application.Current?.Windows;
        if (windows is { Count: > 0 } && windows[0].Page is { } page)
        {
            return page;
        }

        throw new InvalidOperationException("The app window is not available.");
    }

    private static string GetContentType(FileResult file)
    {
        var contentType = file.ContentType?.ToLowerInvariant();
        if (contentType is "image/png" or "image/jpeg" or "image/webp")
        {
            return contentType;
        }

        return Path.GetExtension(file.FileName).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => throw new InvalidOperationException("Choose a PNG, JPEG, or WebP image.")
        };
    }
}
