using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Foundation.Markdown;
using Kram.Core.Chess;

namespace Kram.App.Chess;

// One game of a note: step through it, or jump to any move of any variation.
public sealed partial class GameViewer : ObservableObject
{
    private const string NoteSign = "• ";
    private const int MostAtOnce = 400;

    private readonly Action<string, string> save;
    private readonly List<GamePoint> points = [];
    private readonly bool isLarge;

    // Save replaces the game in the note by one that says more.
    public GameViewer(string pgn, Action<string, string> save)
    {
        this.save = save;
        this.Text = pgn;
        try
        {
            this.Game = Pgn.Read(pgn);
            this.isLarge = this.Game.Points.Skip(MostAtOnce).Any();
            this.At = this.Game.Start;
        }
        catch (ChessException problem)
        {
            this.Problem = Texts.Format("chess.broken", problem.Place);
        }
    }

    public string Text { get; private set; }

    public string Problem { get; } = string.Empty;

    // Null if it cannot be read.
    public ChessGame? Game { get; private set; }

    public bool CanRead => this.Game is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Position), nameof(LastMove), nameof(Label), nameof(Comment), nameof(HasComment), nameof(Moves))]
    [NotifyCanExecuteChangedFor(nameof(BackCommand), nameof(NextCommand))]
    public partial GamePoint? At { get; private set; }

    [ObservableProperty]
    public partial bool IsFlipped { get; set; }

    public Position? Position => this.At?.Position;

    public Move? LastMove => this.At?.Move;

    public string Label => this.At?.Label is { Length: > 0 } label ? label : Texts.Get("chess.start");

    public string Comment => this.At?.Comment ?? string.Empty;

    public bool HasComment => this.Comment.Length > 0 && !this.IsWriting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasComment))]
    public partial bool IsWriting { get; private set; }

    [ObservableProperty]
    public partial string Draft { get; set; } = string.Empty;

    public IReadOnlyList<Block> Moves => this.Game is null ? [] : [new Block(BlockKind.Paragraph, this.WriteMoves())];

    private bool CanGoBack => this.At?.Before is not null;

    private bool CanGoOn => this.At?.Next.Count > 0;

    public void Jump(string target)
    {
        this.Keep();
        if (int.TryParse(target, CultureInfo.InvariantCulture, out var index) && index < this.points.Count)
        {
            this.At = this.points[index];
        }
    }

    public void GoTo(GameViewer other)
    {
        this.IsFlipped = other.IsFlipped;
        this.At = this.Game?.Start.Follow(other.At?.Path() ?? []);
    }

    // Also called when the person goes on without saying that the note is done.
    [RelayCommand]
    public void Keep()
    {
        if (!this.IsWriting)
        {
            return;
        }

        this.IsWriting = false;
        if (this.Draft.Trim() == this.Comment)
        {
            return;
        }

        var (before, path) = (this.Text, this.At!.Path());
        this.Text = Pgn.Annotate(before, this.At, this.Draft);
        this.Game = Pgn.Read(this.Text);
        this.At = this.Game.Start.Follow(path);
        this.save(before, this.Text);
    }

    [RelayCommand]
    private void Write()
    {
        this.Draft = this.Comment;
        this.IsWriting = true;
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back()
    {
        this.Keep();
        this.At = this.At!.Before;
    }

    [RelayCommand(CanExecute = nameof(CanGoOn))]
    private void Next()
    {
        this.Keep();
        this.At = this.At!.Next[0];
    }

    [RelayCommand]
    private void Flip() => this.IsFlipped = !this.IsFlipped;

    private List<Foundation.Markdown.Piece> WriteMoves()
    {
        this.points.Clear();
        var pieces = new List<Foundation.Markdown.Piece>();
        this.WriteLine(this.Game!.Start, pieces);
        return pieces;
    }

    // A variation replaces the move in front of it, so it stands right behind that move. Of a large game, only the line the person is in is written out.
    private void WriteLine(GamePoint from, List<Foundation.Markdown.Piece> pieces)
    {
        var needsNumber = true;
        var way = this.isLarge ? this.WayHere() : [];
        for (var at = from; at.Next.Count > 0;)
        {
            var next = at.Next.FirstOrDefault(way.Contains) ?? at.Next[0];
            this.WriteMove(next, needsNumber, pieces);
            needsNumber = at.Next.Count > 1;
            foreach (var other in at.Next.Where(other => other != next))
            {
                pieces.Add(new("("));
                this.WriteMove(other, needsNumber: true, pieces);
                this.WriteRest(other, pieces);
            }

            at = next;
        }
    }

    private HashSet<GamePoint> WayHere()
    {
        var way = new HashSet<GamePoint>();
        for (var at = this.At; at is not null; at = at.Before)
        {
            way.Add(at);
        }

        return way;
    }

    private void WriteRest(GamePoint variation, List<Foundation.Markdown.Piece> pieces)
    {
        if (!this.isLarge)
        {
            this.WriteLine(variation, pieces);
        }

        var more = this.isLarge && variation.Next.Count > 0 ? " …" : string.Empty;
        pieces[^1] = new($"{pieces[^1].Text.TrimEnd()}{more}) ");
    }

    private void WriteMove(GamePoint point, bool needsNumber, List<Foundation.Markdown.Piece> pieces)
    {
        var text = needsNumber || point.Before!.Position.IsWhiteToMove ? point.Label : point.MoveText + point.Sign;
        pieces.Add(new(text, IsBold: point == this.At, Target: this.points.Count.ToString(CultureInfo.InvariantCulture)));
        pieces.Add(new(point.Comment.Length > 0 ? NoteSign : " "));
        this.points.Add(point);
    }
}
