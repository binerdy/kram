using System.Security.Cryptography;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Chess;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.App.Chess;

// The person answers by moving a piece. Kram plays the other side and remembers which positions were not known.
public sealed partial class QuizPage : Page
{
    private const int Chances = 1_000_000;

    private static readonly TimeSpan LookAtMove = TimeSpan.FromSeconds(0.8);

    private readonly Workspace workspace;
    private readonly bool isWhite;
    private readonly PracticeWay way;
    private readonly MoveMemory memory;
    private readonly ChessPractice practice;
    private readonly Dictionary<GamePoint, string> noteOf;
    private readonly Queue<QuizQuestion> waiting = [];
    private readonly List<QuizQuestion> asked = [];
    private readonly List<QuizQuestion> missed = [];
    private QuizQuestion? question;
    private bool isMissed;

    public QuizPage(Workspace workspace, IReadOnlyList<NoteGame> games, bool isWhite, PracticeWay way)
    {
        this.workspace = workspace;
        this.isWhite = isWhite;
        this.way = way;
        this.noteOf = games.ToDictionary(game => game.Game.Start, game => game.NoteId);
        this.memory = new MoveMemory(workspace.Open.Answers, workspace.Time);
        this.practice = new ChessPractice(new Theory([.. games.Select(game => game.Game)], isWhite), this.memory, () => (double)RandomNumberGenerator.GetInt32(Chances) / Chances);
        this.Begin();
    }

    public override string Title => Texts.Get(this.IsLine ? "chess.wholeLine" : "chess.oneMove");

    public bool IsLine => this.way == PracticeWay.WholeLine;

    public bool IsFlipped => !this.isWhite;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Position), nameof(LastMove))]
    public partial GamePoint Shown { get; private set; } = new(Position.Start);

    [ObservableProperty]
    public partial string Message { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Comment { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial Square? Hint { get; private set; }

    [ObservableProperty]
    public partial bool IsAsking { get; private set; }

    [ObservableProperty]
    public partial bool CanContinue { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Result), nameof(Missed), nameof(Known))]
    public partial bool IsDone { get; private set; }

    [ObservableProperty]
    public partial double Progress { get; private set; }

    public Position Position => this.Shown.Position;

    public Move? LastMove => this.Shown.Move;

    public string Result => Texts.Format("chess.found", this.asked.Count - this.missed.Count, this.asked.Count);

    public string Missed => this.missed.Count > 0
        ? Texts.Format("chess.missed", string.Join(", ", this.missed.Select(question => question.Wanted.Label)))
        : Texts.Get("chess.allFound");

    public string Known => Texts.Format("chess.known", this.practice.Known, this.practice.All);

    public string More => Texts.Get(this.IsLine ? "chess.nextLine" : "chess.morePositions");

    [RelayCommand]
    private void Play(Move move)
    {
        if (!this.IsAsking)
        {
            return;
        }

        var wanted = this.question!.Wanted;
        if (wanted.Move!.Value.IsSameWay(move))
        {
            this.Show(wanted, Texts.Format("chess.right", wanted.Label));
        }
        else if (this.question.AlsoGood.FirstOrDefault(other => other.Move!.Value.IsSameWay(move)) is { } other)
        {
            this.Show(other, Texts.Format("chess.alsoGood", other.Label, wanted.Label));
        }
        else
        {
            this.Miss();
            this.Message = Texts.Format("chess.wrong", MoveText.Print(this.Position, move));
        }
    }

    [RelayCommand]
    private void GiveHint()
    {
        this.Miss();
        this.Hint = this.question!.Wanted.Move!.Value.From;
    }

    [RelayCommand]
    private void GiveAnswer()
    {
        this.Miss();
        this.Show(this.question!.Wanted, Texts.Format("chess.shown", this.question.Wanted.Label));
    }

    [RelayCommand]
    private void Continue()
    {
        if (this.CanContinue)
        {
            this.Ask(this.IsLine ? this.practice.GoOn(this.question!, this.Shown) : this.waiting.FirstOrDefault());
        }
    }

    [RelayCommand]
    private void Begin()
    {
        this.asked.Clear();
        this.missed.Clear();
        if (this.IsLine)
        {
            this.Ask(this.practice.StartLine());
            return;
        }

        foreach (var picked in this.practice.PickPositions())
        {
            this.waiting.Enqueue(picked);
        }

        this.Ask(this.waiting.First());
    }

    [RelayCommand]
    private void Stop() => this.workspace.Navigator.Back();

    private void Ask(QuizQuestion? next)
    {
        this.waiting.TryDequeue(out _);
        this.question = next;
        this.CanContinue = false;
        this.isMissed = false;
        this.IsAsking = next is not null;
        if (next is not null)
        {
            if (!this.asked.Contains(next))
            {
                this.asked.Add(next);
            }

            this.Progress = (double)(this.asked.Count - 1) / (this.asked.Count + this.waiting.Count);
            this.Shown = next.At;
            this.Comment = this.Shown.Comment;
            var task = Texts.Get(this.isWhite ? "chess.findWhite" : "chess.findBlack");
            this.Message = this.Shown.Before is null ? task : $"{Texts.Format("chess.after", this.Shown.Label)} {task}";
        }

        this.IsDone = next is null;
    }

    private void Show(GamePoint played, string message)
    {
        if (!this.isMissed)
        {
            this.Remember(isFound: true);
        }

        this.IsAsking = false;
        this.Hint = null;
        this.Shown = played;
        this.Comment = played.Comment;
        this.Message = message;
        this.CanContinue = true;
        if (this.Comment.Length == 0 && !this.isMissed)
        {
            _ = this.ContinueSoonAsync(this.question!);
        }
    }

    // Nothing to read here, so it goes on by itself.
    private async Task ContinueSoonAsync(QuizQuestion answered)
    {
        await Task.Delay(LookAtMove, CancellationToken.None);
        if (this.question == answered && this.workspace.IsOpen)
        {
            this.Continue();
        }
    }

    private void Miss()
    {
        if (this.isMissed)
        {
            return;
        }

        this.isMissed = true;
        this.AddCard();
        this.Remember(isFound: false);
        if (!this.missed.Contains(this.question!))
        {
            this.missed.Add(this.question!);
        }

        if (!this.IsLine)
        {
            this.waiting.Enqueue(this.question!);
        }
    }

    private void Remember(bool isFound)
    {
        this.memory.Add(this.question!.At.Position, isFound);
        this.workspace.Open.NoteWaiting();
    }

    private void AddCard()
    {
        var at = this.question!.At;
        var (cards, id) = (this.workspace.Open.Cards, ChessCard.IdOf(at.Position));
        if (cards.Find(id) is null)
        {
            var text = Texts.Format(this.isWhite ? "chess.cardWhite" : "chess.cardBlack", at.Label is { Length: > 0 } label ? label : Texts.Get("chess.start"));
            cards.Add(this.noteOf[at.First], ChessCard.Draft(text, this.question), id);
        }
    }
}
