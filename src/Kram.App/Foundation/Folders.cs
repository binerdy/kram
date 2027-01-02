using System.Text;
using Avalonia.Platform.Storage;

namespace Kram.App.Foundation;

public class Folders(Func<IStorageProvider?> storage)
{
    // Old files are often not written in UTF-8.
    public static string Decode(byte[] content)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(content);
        }
    }

    // Null if the person changed their mind.
    public virtual async Task<string?> ChooseAsync(string title)
    {
        var picked = storage() is { } provider ? await provider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title }) : [];
        if (picked is not [var folder])
        {
            return null;
        }

        using (folder)
        {
            return folder.TryGetLocalPath();
        }
    }

    // Null if the person changed their mind.
    public virtual async Task<PickedFile?> OpenFileAsync(string title)
    {
        var picked = storage() is { } provider ? await provider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title }) : [];
        if (picked is not [var file])
        {
            return null;
        }

        using (file)
        {
            await using var stream = await file.OpenReadAsync();
            using var content = new MemoryStream();
            await stream.CopyToAsync(content);
            return new PickedFile(file.Name, Decode(content.ToArray()));
        }
    }

    // Null if the person changed their mind.
    public virtual async Task<Stream?> CreateFileAsync(string title, string name)
    {
        if (storage() is not { } provider || await provider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = title, SuggestedFileName = name }) is not { } file)
        {
            return null;
        }

        using (file)
        {
            return await file.OpenWriteAsync();
        }
    }
}
