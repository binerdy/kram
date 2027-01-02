using Kram.App.Chess;
using Kram.App.Finances;

namespace Kram.App.Extras;

public static class BuiltInExtras
{
    public static IReadOnlyList<IExtra> All { get; } = [new ChessExtra(), new FinanceExtra()];
}
