using Avalonia.Platform.Storage;

namespace Kram.App.Foundation;

public class Folders(Func<IStorageProvider?> storage)
{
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
