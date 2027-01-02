using System.Buffers;
using System.Text.RegularExpressions;
using Kram.App.Foundation;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// After "@" or "[[" come notes, and the chosen one becomes a link in the text.
public static partial class LinkOffers
{
    private const int Most = 7;

    private static readonly SearchValues<char> EndsOfSentences = SearchValues.Create(".,;:!?");

    public static Offers? Find(Notebook notebook, string before, string ownId)
    {
        var wish = WishPattern().Match(before);
        if (!wish.Success)
        {
            return null;
        }

        var typed = wish.Groups["name"].Value;
        var isSurelyALink = wish.Groups["sign"].Value == "[[" || SourceLine.IsAt(before, wish.Index);
        var found = NoteSearch.Find(notebook.All, typed).Where(note => note.Id != ownId).Take(Most).Select(note => new Offer(new NoteItem(note).Name, () => LinkMarkdown.Print(note.Name, note.Id))).ToList();
        var name = typed.Trim();
        var canBeNew = name.Length > 0
            && (isSurelyALink || !name.AsSpan().ContainsAny(EndsOfSentences))
            && found.TrueForAll(offer => !offer.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        // An "@" may be just text, and then Enter at the end of the line must not create a note.
        return new Offers(wish.Index, canBeNew ? [.. found, new Offer(Texts.Format("link.create", name), () => Create(notebook, name))] : found, found.Count > 0 || isSurelyALink);
    }

    private static string Create(Notebook notebook, string name)
    {
        var note = notebook.Save(new Note { Name = name });
        return LinkMarkdown.Print(note.Name, note.Id);
    }

    // The nearest sign before the caret. An "@" within a mail or web address is none.
    [GeneratedRegex(@"(?:(?<sign>\[\[)|(?<![\p{L}\p{N}._%+/-])(?<sign>@)(?!\s))(?<name>[^\[\]\n]*?)$", RegexOptions.RightToLeft)]
    private static partial Regex WishPattern();
}
