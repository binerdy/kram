using Kram.App.Chess;

namespace Kram.App.Extras;

public static class BuiltInExtras
{
    public static IReadOnlyList<IExtra> All { get; } = [new ChessExtra()];
}
