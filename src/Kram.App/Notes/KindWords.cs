using Kram.App.Foundation;
using Kram.Core.Notes;

namespace Kram.App.Notes;

public static class KindWords
{
    public static string NameOf(NoteKind kind) => Texts.Get($"kind.{kind}");
}
