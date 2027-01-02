using Kram.Core.Foundation.Storage;

namespace Kram.App.Notes;

// Which topics are folded in the list. Sealed, because it tells what somebody writes about.
public sealed class FoldedTopics(SealedFolder folder)
{
    private const string Name = "folded";

    private readonly HashSet<string> ids = [.. folder.ReadAll().Where(stored => stored.Name == Name).SelectMany(stored => stored.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries))];

    public bool Has(string id) => this.ids.Contains(id);

    public void Set(string id, bool isFolded)
    {
        if (isFolded ? this.ids.Add(id) : this.ids.Remove(id))
        {
            folder.Write(Name, string.Join('\n', this.ids.Order(StringComparer.Ordinal)));
        }
    }
}
