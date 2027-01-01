using Kram.Core.Remembering;

namespace Kram.Core.Syncing.Shelves;

public sealed class CardShelf(CardBox cards) : IShelf
{
    public string Kind => "cards";

    public IEnumerable<ShelfItem> Items => cards.All.Select(card => new ShelfItem(card.Id, CardBox.Print(card), card.NoteId));

    public IReadOnlyDictionary<string, IReadOnlySet<string>> Deleted => cards.Deleted;

    public string? Find(string name) => cards.Find(name) is { } card ? CardBox.Print(card) : null;

    public void Put(string name, string text) => cards.TakeOver(CardBox.Read(name, text));

    public void Remove(string name) => cards.TakeOverDeletion(name);

    public void NoteDeletion(string name, IEnumerable<string> marks) => cards.NoteDeletion(name, marks);

    public void Announce() => cards.Announce();

    public Combined Combine(string name, string? before, string mine, string theirs) => new(CardBox.Print(
        CardMerge.Combine(before is null ? null : CardBox.Read(name, before), CardBox.Read(name, mine), CardBox.Read(name, theirs))));
}
