using System.Text.RegularExpressions;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// After "#" come the tags used so far, so that the same thing is not called "exam" here and "exams" there.
public static partial class TagOffers
{
    private const int Most = 7;

    public static Offers? Find(Notebook notebook, string before, string ownId)
    {
        var wish = WishPattern().Match(before);
        if (!wish.Success)
        {
            return null;
        }

        var typed = wish.Groups["tag"].Value;
        var tags = NoteTags.UsedIn(notebook.All.Where(note => note.Id != ownId))
            .Where(tag => tag.Contains(typed, StringComparison.CurrentCultureIgnoreCase))
            .OrderByDescending(tag => tag.StartsWith(typed, StringComparison.CurrentCultureIgnoreCase))
            .Take(Most)
            .ToList();

        // A tag written to its end needs no help, and Enter then starts a new line.
        return new Offers(wish.Index, tags.Contains(typed, StringComparer.CurrentCultureIgnoreCase) ? [] : [.. tags.Select(tag => new Offer($"#{tag}", () => $"#{tag} "))], HasFavourite: typed.Length > 0);
    }

    [GeneratedRegex(@"(?<![^\s(*])#(?<tag>[\p{L}\p{M}\p{N}_/-]*)$", RegexOptions.RightToLeft)]
    private static partial Regex WishPattern();
}
