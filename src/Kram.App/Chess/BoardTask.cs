using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Extras;
using Kram.App.Foundation;
using Kram.Core.Chess;
using Kram.Core.Remembering;

namespace Kram.App.Chess;

// Asks for the move in one position. The move on the board is the answer.
public sealed partial class BoardTask(ChessCard card) : CardTask
{
    [ObservableProperty]
    public partial Position Position { get; private set; } = card.Position;

    [ObservableProperty]
    public partial bool CanMove { get; private set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVerdict))]
    public partial string Verdict { get; private set; } = string.Empty;

    public bool HasVerdict => this.Verdict.Length > 0;

    public bool IsFlipped => !card.Position.IsWhiteToMove;

    public override void ShowSolution()
    {
        this.CanMove = false;
        this.Position = card.Position.Play(card.Good[0]);
    }

    [RelayCommand]
    private void Play(Move move)
    {
        if (this.CanMove)
        {
            var isFound = card.Good.Any(good => good.IsSameWay(move));
            this.Verdict = Texts.Format(isFound ? "chess.right" : "chess.notRight", MoveText.Print(card.Position, move));
            this.Finish(isFound);
        }
    }
}
