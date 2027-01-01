using Kram.Core.Remembering;

namespace Kram.Core.Syncing.Shelves;

// Answers are only ever added, so both sides together are always right.
public sealed class AnswerShelf(AnswerLog answers) : IShelf
{
    private const char LineEnd = '\n';

    public string Kind => "answers";

    public IEnumerable<ShelfItem> Items => answers.Texts.Select(file => new ShelfItem(file.Key, file.Value));

    public IReadOnlyDictionary<string, IReadOnlySet<string>> Deleted { get; } = new Dictionary<string, IReadOnlySet<string>>();

    public string? Find(string name) => answers.Texts.GetValueOrDefault(name);

    public void Put(string name, string text) => answers.TakeOver(name, text);

    public void Remove(string name)
    {
        // An answer that was given stays given.
    }

    public void NoteDeletion(string name, IEnumerable<string> marks)
    {
        // Nothing is ever deleted here.
    }

    public void Announce() => answers.Announce();

    public Combined Combine(string name, string? before, string mine, string theirs) =>
        new(string.Join(LineEnd, mine.Split(LineEnd).Union(theirs.Split(LineEnd)).Order(StringComparer.Ordinal)));
}
