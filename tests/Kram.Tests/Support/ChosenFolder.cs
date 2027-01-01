using Kram.App.Foundation;

namespace Kram.Tests.Support;

internal sealed class ChosenFolder(string path) : Folders(() => null)
{
    public override Task<string?> ChooseAsync(string title) => Task.FromResult<string?>(path);

    public override Task<Stream?> CreateFileAsync(string title, string name)
    {
        Directory.CreateDirectory(path);
        return Task.FromResult<Stream?>(File.Create(Path.Combine(path, name)));
    }
}
