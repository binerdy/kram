using System.Globalization;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Kram.Core.Chess;

namespace Kram.App.Chess;

// Tap a piece and then a square, or drag the piece there. Only moves that the rules allow are passed on.
public sealed partial class ChessBoard : Control
{
    private const double LargestSize = 560;
    private const double NameSize = 10;

    private static readonly ImmutableSolidColorBrush LightSquare = new(Color.Parse("#ECE8F7"));
    private static readonly ImmutableSolidColorBrush DarkSquare = new(Color.Parse("#9A8CCB"));
    private static readonly ImmutableSolidColorBrush Moved = new(Color.Parse("#73F2C14E"));
    private static readonly ImmutableSolidColorBrush Hinted = new(Color.Parse("#A63FA66B"));
    private static readonly ImmutableSolidColorBrush Target = new(Color.Parse("#66201A35"));
    private static readonly ImmutableSolidColorBrush White = new(Color.Parse("#FFFFFF"));
    private static readonly ImmutableSolidColorBrush Black = new(Color.Parse("#2B2540"));
    private static readonly ImmutablePen Outline = new(new ImmutableSolidColorBrush(Color.Parse("#17151F")), 1.4, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
    private static readonly ImmutablePen LightOutline = new(new ImmutableSolidColorBrush(Color.Parse("#D9D2F0")), 1.3, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);

    private Square? chosen;
    private Point? dragged;

    static ChessBoard() => AffectsRender<ChessBoard>(PositionProperty, IsFlippedProperty, LastMoveProperty, HintProperty);

    [GeneratedStyledProperty]
    public partial Position? Position { get; set; }

    [GeneratedStyledProperty]
    public partial bool IsFlipped { get; set; }

    [GeneratedStyledProperty]
    public partial Move? LastMove { get; set; }

    [GeneratedStyledProperty]
    public partial Square? Hint { get; set; }

    [GeneratedStyledProperty]
    public partial bool CanMove { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? Play { get; set; }

    private double Side => Math.Min(this.Bounds.Width, this.Bounds.Height) / Square.PerSide;

    public Point CenterOf(Square square) => this.AreaOf(square).Center;

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        foreach (var square in Square.All)
        {
            this.DrawSquare(context, square);
        }

        if (this.Position is not { } position)
        {
            return;
        }

        foreach (var square in Square.All.Where(square => this.dragged is null || square != this.chosen))
        {
            this.DrawPiece(context, position.At(square), this.AreaOf(square).Position);
        }

        if (this.chosen is { } from)
        {
            foreach (var to in position.Moves.Where(move => move.From == from).Select(move => move.To).Distinct())
            {
                context.DrawEllipse(Target, null, this.CenterOf(to), this.Side / 7, this.Side / 7);
            }

            if (this.dragged is { } point)
            {
                this.DrawPiece(context, position.At(from), point - new Point(this.Side / 2, this.Side / 2));
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = Math.Min(LargestSize, Math.Min(availableSize.Width, availableSize.Height));
        return new Size(size, size);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PositionProperty || change.Property == CanMoveProperty)
        {
            this.Choose(null);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!this.CanMove || this.Position is not { } position || this.SquareAt(e.GetPosition(this)) is not { } square)
        {
            return;
        }

        // Otherwise dragging a piece on a phone would scroll the page.
        e.PreventGestureRecognition();
        e.Handled = true;
        if (this.TryPlay(square))
        {
            return;
        }

        this.Choose(position.At(square)?.IsWhite == position.IsWhiteToMove ? square : null);
        if (this.chosen is not null)
        {
            e.Pointer.Capture(this);
            this.dragged = e.GetPosition(this);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (this.dragged is not null)
        {
            this.dragged = e.GetPosition(this);
            this.InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (this.dragged is null)
        {
            return;
        }

        e.Pointer.Capture(null);
        this.dragged = null;
        this.InvalidateVisual();
        if (this.SquareAt(e.GetPosition(this)) is { } square)
        {
            this.TryPlay(square);
        }
    }

    private static FormattedText Write(string text, IBrush brush) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, weight: FontWeight.SemiBold), NameSize, brush);

    private bool TryPlay(Square to)
    {
        var moves = this.Position!.Moves.Where(move => move.From == this.chosen && move.To == to).ToList();
        if (moves.Count == 0)
        {
            return false;
        }

        this.Choose(null);
        this.Play?.Execute(moves[0]);
        return true;
    }

    private void Choose(Square? square)
    {
        this.chosen = square;
        this.dragged = null;
        this.InvalidateVisual();
    }

    private Square? SquareAt(Point point)
    {
        var (column, row) = ((int)Math.Floor(point.X / this.Side), (int)Math.Floor(point.Y / this.Side));
        var square = this.IsFlipped ? new Square(Square.PerSide - 1 - column, row) : new Square(column, Square.PerSide - 1 - row);
        return square.IsOnBoard ? square : null;
    }

    private Rect AreaOf(Square square)
    {
        var (column, row) = this.IsFlipped ? (Square.PerSide - 1 - square.File, square.Rank) : (square.File, Square.PerSide - 1 - square.Rank);
        return new Rect(column * this.Side, row * this.Side, this.Side, this.Side);
    }

    private void DrawSquare(DrawingContext context, Square square)
    {
        var area = this.AreaOf(square);
        context.FillRectangle(square.IsLight ? LightSquare : DarkSquare, area);
        if (square == this.LastMove?.From || square == this.LastMove?.To || square == this.chosen)
        {
            context.FillRectangle(Moved, area);
        }

        if (square == this.Hint)
        {
            context.FillRectangle(Hinted, area);
        }

        var ink = square.IsLight ? DarkSquare : LightSquare;
        if (area.X == 0)
        {
            context.DrawText(Write(square.Name[1..], ink), area.TopLeft + new Point(3, 1));
        }

        if (area.Bottom > (this.Side * Square.PerSide) - 1)
        {
            var text = Write(square.Name[..1], ink);
            context.DrawText(text, area.BottomRight - new Point(text.Width + 3, text.Height + 1));
        }
    }

    private void DrawPiece(DrawingContext context, Piece? shown, Point corner)
    {
        if (shown is not { } piece)
        {
            return;
        }

        using (context.PushTransform(Matrix.CreateScale(this.Side / PiecePictures.Size, this.Side / PiecePictures.Size) * Matrix.CreateTranslation(corner.X, corner.Y)))
        {
            context.DrawGeometry(piece.IsWhite ? White : Black, Outline, PiecePictures.Of(piece.Kind));
            if (PiecePictures.DetailsOf(piece.Kind) is { } details)
            {
                context.DrawGeometry(null, piece.IsWhite ? Outline : LightOutline, details);
            }
        }
    }
}
