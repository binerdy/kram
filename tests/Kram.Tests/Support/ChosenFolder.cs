using Kram.App.Foundation;

namespace Kram.Tests.Support;

internal sealed class ChosenFolder(string path) : Folders(() => null)
{
    public override Task<string?> ChooseAsync(string title) => Task.FromResult<string?>(path);
}
