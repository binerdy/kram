using Kram.App.Foundation;

namespace Kram.Tests.Support;

internal sealed class ChosenFolder(string path) : Folders(() => null)
{
    public PickedFile? File { get; set; }

    public override Task<string?> ChooseAsync(string title) => Task.FromResult<string?>(path);

    public override Task<PickedFile?> OpenFileAsync(string title) => Task.FromResult(this.File);

    public override Task<Stream?> CreateFileAsync(string title, string name)
    {
        Directory.CreateDirectory(path);
        return Task.FromResult<Stream?>(System.IO.File.Create(Path.Combine(path, name)));
    }
}
