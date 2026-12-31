using Kram.App.Foundation;

namespace Kram.App.Remembering;

public sealed record TopicRow(string Name, IReadOnlySet<string> NoteIds, int Count)
{
    public string Size => Texts.Format("cards.count", this.Count);
}
