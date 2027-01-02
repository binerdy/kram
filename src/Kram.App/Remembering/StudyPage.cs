using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Foundation.Markdown;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.Core.Chess;
using Kram.Core.Remembering;

namespace Kram.App.Remembering;

// Goes through some cards one by one. A card that was not known comes again before the end.
public sealed partial class StudyPage : Page
{
    private readonly Workspace workspace;
    private readonly Queue<Flashcard> waiting;
    private readonly int total;
    private int known;
    private bool isFound;

    public StudyPage(Workspace workspace, IReadOnlyList<Flashcard> cards)
    {
        this.workspace = workspace;
        this.waiting = new Queue<Flashcard>(cards);
        this.total = cards.Count;
        this.Next();
    }

    public override string Title => Texts.Get("cards.title");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Question), nameof(Solution), nameof(NoteName), nameof(IsDone), nameof(Progress), nameof(Done), nameof(CanTurn), nameof(CanAnswer), nameof(CanGoOn), nameof(Board), nameof(Position), nameof(IsFlipped))]
    public partial Flashcard? Card { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTurn), nameof(CanAnswer), nameof(CanGoOn), nameof(Position))]
    public partial bool IsTurned { get; private set; }

    public IReadOnlyList<Block> Question => MarkdownReader.Read(ChessCard.WithoutPosition(this.Card?.Question ?? string.Empty));

    public IReadOnlyList<Block> Solution => MarkdownReader.Read(this.Card?.Solution ?? string.Empty);

    public ChessCard? Board => this.Card is { } card ? ChessCard.Read(card) : null;

    public Position? Position => this.Board is { } board && this.IsTurned ? board.Position.Play(board.Good[0]) : this.Board?.Position;

    public bool IsFlipped => this.Board?.Position.IsWhiteToMove == false;

    // What came of a move on the board.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVerdict))]
    public partial string Verdict { get; private set; } = string.Empty;

    public bool HasVerdict => this.Verdict.Length > 0;

    public string NoteName => this.Card is { } card && this.workspace.Open.Notebook.Find(card.NoteId) is { } note ? new NoteItem(note).Name : string.Empty;

    public bool IsDone => this.Card is null;

    public bool CanTurn => this.Card is not null && !this.IsTurned;

    public bool CanAnswer => this.Card is not null && this.IsTurned && this.Board is null;

    // On a board the move was the answer.
    public bool CanGoOn => this.Card is not null && this.IsTurned && this.Board is not null;

    public double Progress => this.total == 0 ? 1 : (double)this.known / this.total;

    public string Done => Texts.Format("study.done", this.total);

    [RelayCommand]
    private void Turn() => this.IsTurned = this.Card is not null;

    [RelayCommand]
    private void Play(Move move)
    {
        if (this.Board is { } board && this.CanTurn)
        {
            this.isFound = board.Good.Any(good => good.IsSameWay(move));
            this.Verdict = Texts.Format(this.isFound ? "chess.right" : "chess.notRight", MoveText.Print(board.Position, move));
            this.Turn();
        }
    }

    [RelayCommand]
    private void Answer(Answer answer)
    {
        if (this.CanAnswer)
        {
            this.Settle(answer);
        }
    }

    [RelayCommand]
    private void GoOn()
    {
        if (this.CanGoOn)
        {
            this.Settle(this.isFound ? Core.Remembering.Answer.Good : Core.Remembering.Answer.NotKnown);
        }
    }

    [RelayCommand]
    private void OpenNote()
    {
        if (this.Card is { } card)
        {
            this.workspace.ShowNote(card.NoteId);
        }
    }

    [RelayCommand]
    private void Stop() => this.workspace.Navigator.Back();

    private void Settle(Answer answer)
    {
        var card = this.Card!;
        this.workspace.Open.Plan.Answer(card, answer);
        this.workspace.Open.NoteWaiting();
        if (answer == Core.Remembering.Answer.NotKnown)
        {
            this.waiting.Enqueue(card);
        }
        else
        {
            this.known++;
        }

        this.Next();
    }

    private void Next()
    {
        this.isFound = false;
        this.IsTurned = false;
        this.Verdict = string.Empty;
        this.Card = this.waiting.TryDequeue(out var next) ? next : null;
    }
}
