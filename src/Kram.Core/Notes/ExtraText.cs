using Kram.Core.Foundation.Texts;

namespace Kram.Core.Notes;

// What extras keep in notes and cards has a language of its own. It is theirs to show, and nothing to read as words.
public static class ExtraText
{
    public static IReadOnlyList<string> Languages { get; } = ["pgn", "fen", "finance"];

    public static string Without(string text) => Languages.Aggregate(text, FencedText.Without);
}
