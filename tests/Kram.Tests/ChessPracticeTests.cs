using Kram.Core.Chess;
using Kram.Core.Foundation.Sealing;
using Kram.Core.Foundation.Storage;
using Kram.Core.Notes;
using Kram.Core.Remembering;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class ChessPracticeTests : IDisposable
{
    private const string Opening = "1. e4 e5 (1... c5 2. Nf3 d6 (2... Nc6 3. d4) 3. d4) (1... e6 2. d4) 2. Nf3 Nc6 3. Bb5";

    private readonly TestClock clock = new();
    private readonly string folder = Directory.CreateTempSubdirectory("kram-practice").FullName;
    private readonly SealingKey key = SealingKey.From(new byte[32], "test");
    private readonly AnswerLog log;
    private readonly MoveMemory memory;

    public ChessPracticeTests()
    {
        this.log = new AnswerLog(new SealedFolder(this.folder, this.key), "desk");
        this.memory = new MoveMemory(this.log, this.clock);
    }

    public void Dispose()
    {
        this.key.Dispose();
        Directory.Delete(this.folder, recursive: true);
    }

    [Fact]
    public void Every_position_of_the_own_side_can_be_asked_for() =>
        Assert.Equal(["1. e4", "2. d4", "2. Nf3", "2. Nf3", "3. Bb5", "3. d4", "3. d4"], Read(isWhite: true, Opening).Questions.Select(question => question.Wanted.Label).Order(StringComparer.OrdinalIgnoreCase));

    [Fact]
    public void A_mistake_is_never_asked_for()
    {
        const string Game = "1. e4 e5 2. Qh5? (2. Nf3 Nc6) (2. Nc3) Nc6 3. Bc4 Nf6?? 4. Qxf7#";
        var questions = Read(isWhite: true, Game).Questions.ToList();

        Assert.Equal(["1. e4", "2. Nf3", "3. Bc4", "4. Qxf7#"], questions.Select(question => question.Wanted.Label));
        Assert.Equal(["2. Nc3"], questions[1].AlsoGood.Select(move => move.Label));
        Assert.Equal(["1... e5", "2... Nc6"], Read(isWhite: false, "1. e4 e5 2. Qh5 Nc6 3. Bc4 Nf6??").Questions.Select(question => question.Wanted.Label));
    }

    [Fact]
    public void Several_games_are_one_theory_whatever_the_order_of_moves()
    {
        var theory = Read(isWhite: true, "1. d4 d5 2. c4 e6 3. Nc3", "1. c4 e6 2. d4 d5 3. Nf3");

        var start = theory.Questions.First();
        Assert.Equal(["1. d4", "1. c4"], start.AlsoGood.Prepend(start.Wanted).Select(move => move.Label));
        var third = Assert.Single(theory.Questions, question => question.Wanted.Label == "3. Nc3");
        Assert.Equal(["3. Nf3"], third.AlsoGood.Select(move => move.Label));
    }

    [Theory]
    [InlineData(Opening, true)]
    [InlineData("1. e4 c6 2. d4 (2. Nc3 d5) (2. Nf3 d5) d5", false)]
    [InlineData("1. e4 e5", true)]
    public void The_side_with_fewer_choices_is_the_one_to_learn(string game, bool isForWhite) => Assert.Equal(isForWhite, Pgn.Read(game).IsForWhite);

    [Fact]
    public void A_line_answers_for_the_other_side_until_it_ends()
    {
        Assert.Equal(["1. e4", "2. Nf3", "3. Bb5"], PlayLine(this.Practise(Read(isWhite: true, Opening), () => 0)));
        Assert.Equal(["1. e4", "2. d4"], PlayLine(this.Practise(Read(isWhite: true, Opening), () => 0.999)));
    }

    [Fact]
    public void A_line_follows_the_other_good_move_if_the_person_plays_it()
    {
        var practice = this.Practise(Read(isWhite: true, "1. d4 (1. e4 e5 2. Nf3) d5 2. c4"), () => 0);
        var start = practice.StartLine()!;

        Assert.Equal("2. Nf3", practice.GoOn(start, Assert.Single(start.AlsoGood))!.Wanted.Label);
    }

    [Fact]
    public void After_a_better_move_without_more_to_it_the_game_goes_on_as_it_was_played() =>
        Assert.Equal(["1. e4", "2. Nf3", "3. Bc4", "4. Qxf7#"], PlayLine(this.Practise(Read(isWhite: true, "1. e4 e5 2. Qh5? (2. Nf3) Nc6 3. Bc4 Nf6?? 4. Qxf7#"), () => 0)));

    [Fact]
    public void A_line_ends_when_a_position_comes_back() =>
        Assert.Equal(["1. Nf3", "2. Ng1"], PlayLine(this.Practise(Read(isWhite: true, "1. Nf3 Nf6 2. Ng1 Ng8 3. Nf3 Nf6 4. Ng1 Ng8"), () => 0)));

    [Fact]
    public void A_line_with_a_miss_comes_far_more_often_than_lines_that_are_known()
    {
        var theory = Read(isWhite: true, Opening);
        foreach (var question in theory.Questions)
        {
            this.memory.Add(question.At.Position, isFound: question.At.Label != "1... e6");
        }

        var ends = Enumerable.Range(0, 100).Select(step => PlayLine(this.Practise(theory, () => step / 100.0))[^1]).CountBy(label => label).ToDictionary();

        Assert.InRange(ends["2. d4"], 90, 99);
        Assert.Equal(2, ends.Count(end => end.Key != "2. d4"));
    }

    [Fact]
    public void Single_positions_come_in_the_order_of_need()
    {
        var theory = Read(isWhite: true, Opening);
        foreach (var question in theory.Questions)
        {
            this.memory.Add(question.At.Position, isFound: question.Wanted.Label != "3. Bb5");
        }

        var practice = this.Practise(theory, () => 0.5);
        Assert.Equal("3. Bb5", practice.PickPositions()[0].Wanted.Label);
        Assert.Equal((7, 6), (practice.All, practice.Known));
    }

    [Fact]
    public void The_need_falls_with_success_and_grows_with_mistakes_and_time()
    {
        var position = Position.Start;
        Assert.Equal(1, this.memory.NeedFor(position));

        this.memory.Add(position, isFound: false);
        var afterMiss = this.memory.NeedFor(position);
        this.memory.Add(position, isFound: true);
        var afterSuccess = this.memory.NeedFor(position);
        this.clock.Pass(TimeSpan.FromDays(2));
        var later = this.memory.NeedFor(position);

        Assert.True(afterMiss > 1);
        Assert.True(afterSuccess < 1);
        Assert.InRange(later, afterSuccess, afterMiss);
        Assert.True(later > 1);
    }

    [Fact]
    public void Playing_the_same_move_again_on_the_same_day_is_written_down_once()
    {
        this.memory.Add(Position.Start, isFound: true);
        this.memory.Add(Position.Start, isFound: true);
        Assert.Single(this.log.ByCard[ChessCard.IdOf(Position.Start)]);

        this.memory.Add(Position.Start, isFound: false);
        this.memory.Add(Position.Start, isFound: true);
        Assert.Equal(3, this.log.ByCard[ChessCard.IdOf(Position.Start)].Count());
    }

    [Fact]
    public void A_position_has_the_same_id_however_it_came_about()
    {
        var one = Pgn.Read("1. d4 Nf6 2. c4").Points.Last().Position;
        var other = Pgn.Read("1. c4 Nf6 2. d4").Points.Last().Position;

        Assert.Equal(ChessCard.IdOf(one), ChessCard.IdOf(other));
        Assert.NotEqual(ChessCard.IdOf(one), ChessCard.IdOf(Position.Start));
        Assert.NotEqual(
            ChessCard.IdOf(Fen.Read("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 2")),
            ChessCard.IdOf(Fen.Read("4k3/8/8/3pP3/8/8/8/4K3 w - - 0 2")));
    }

    [Fact]
    public void A_position_that_was_missed_makes_a_flashcard_that_knows_the_right_moves()
    {
        var question = Read(isWhite: true, "1. e4 e5 2. Nf3! {It attacks.} (2. Nc3) Nc6").Questions.ElementAt(1);

        var draft = ChessCard.Draft("What does White play?", question);
        var card = new Flashcard("card-1", "a-1", draft.Question, draft.Solution, default);

        Assert.Equal("2. Nf3! / 2. Nc3\n\nIt attacks.", draft.Solution);
        Assert.Equal("What does White play?", ExtraText.Without(draft.Question));
        Assert.Equal(["Nf3", "Nc3"], ChessCard.Read(card)!.Good.Select(move => MoveText.Print(question.At.Position, move)));
        Assert.Null(ChessCard.Read(card with { Question = "What is a fork?" }));
    }

    private static Kram.Core.Chess.Theory Read(bool isWhite, params string[] games) => new([.. games.Select(Pgn.Read)], isWhite);

    private static List<string> PlayLine(ChessPractice practice)
    {
        var moves = new List<string>();
        for (var question = practice.StartLine(); question is not null; question = practice.GoOn(question, question.Wanted))
        {
            moves.Add(question.Wanted.Label);
        }

        return moves;
    }

    private ChessPractice Practise(Kram.Core.Chess.Theory theory, Func<double> chance) => new(theory, this.memory, chance);
}
