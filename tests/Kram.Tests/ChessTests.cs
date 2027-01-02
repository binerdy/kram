using Kram.Core.Chess;
using Kram.Core.Notes;
using Kram.Tests.Support;

namespace Kram.Tests;

public sealed class ChessTests
{
    // Morphy at the opera, with a variation at Black's third move.
    public const string Opera = """
        [Event "Paris Opera"]
        [Date "1858.??.??"]
        [White "Paul Morphy"]
        [Black "?"]
        [Result "1-0"]

        1. e4 e5 2. Nf3 d6 3. d4 Bg4 {The bishop will have to give up the pin. [%cal Gg4f3]} (3... exd4 4. Nxd4 Nf6 5. Nc3) 4. dxe5
        Bxf3 5. Qxf3 dxe5 6. Bc4 Nf6 7. Qb3 Qe7 8. Nc3 c6 9. Bg5 b5? 10. Nxb5 cxb5 11. Bxb5+ Nbd7 12. O-O-O Rd8 13. Rxd7 Rxd7
        14. Rd1 Qe6 15. Bxd7+ Nxd7 16. Qb8+ Nxb8 17. Rd8# 1-0
        """;

    // The numbers are published for these positions: https://www.chessprogramming.org/Perft_Results
    [Theory]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 4, 197281)]
    [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3, 97862)]
    [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4, 43238)]
    [InlineData("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3, 9467)]
    [InlineData("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3, 62379)]
    public void Every_possible_move_is_found_and_no_other(string fen, int depth, int expected) => Assert.Equal(expected, Count(Fen.Read(fen), depth));

    [Theory]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
    [InlineData("rnbqkbnr/ppp1pppp/8/3pP3/8/8/PPPP1PPP/RNBQKBNR w Kq d6 0 3")]
    [InlineData("8/8/8/8/8/8/8/K6k b - - 12 80")]
    public void A_position_fits_into_one_line(string fen) => Assert.Equal(fen, Fen.Print(Fen.Read(fen)));

    [Theory]
    [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "0-0-0", "O-O-O")]
    [InlineData("4k3/P7/8/8/8/8/8/4K3 w - - 0 1", "a8Q", "a8=Q+")]
    [InlineData("4k3/8/8/8/8/8/8/R3K2R w - - 0 1", "Rad1", "Rd1")]
    [InlineData("4k3/8/8/R7/8/8/8/R3K3 w - - 0 1", "R1a3", "R1a3")]
    [InlineData("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "exd6", "exd6")]
    [InlineData("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1", "Ra8", "Ra8#")]
    public void Moves_are_read_however_they_are_written(string fen, string written, string expected)
    {
        var position = Fen.Read(fen);

        Assert.Equal(expected, MoveText.Print(position, MoveText.Read(position, written)!.Value));
    }

    [Fact]
    public void A_game_keeps_its_comments_marks_and_variations()
    {
        var game = Pgn.Read(Opera);
        var line = Line(game.Start).ToList();

        Assert.Equal(("Paris Opera", string.Empty), (game.Get("Event"), game.Get("Black")));
        Assert.Equal("17. Rd8#", line[^1].Label);
        Assert.True(line[^1].Position.IsMate);
        Assert.Equal("The bishop will have to give up the pin.", line.Single(point => point.Label == "3... Bg4").Comment);
        Assert.True(line.Single(point => point.Label == "9... b5?").IsMistake);
        Assert.Equal(["3... Bg4", "3... exd4"], line.Single(point => point.Label == "3. d4").Next.Select(next => next.Label));
        Assert.Equal("5. Nc3", Line(line.Single(point => point.Label == "3. d4").Next[1]).Last().Label);
    }

    [Fact]
    public void A_file_may_hold_many_games()
    {
        var games = Pgn.Split($"{Opera}\n\n[Event \"Two\"]\n\n1. e4 {{1-0 is no result here}} e5 *\n\n[Event \"Three\"]\n1.e4\n\n[Event \"Four\"]\n1.d4").ToList();

        Assert.Equal([Opera, "[Event \"Two\"]\n\n1. e4 {1-0 is no result here} e5 *", "[Event \"Three\"]\n1.e4", "[Event \"Four\"]\n1.d4"], games);
        Assert.Empty(Pgn.Split("Just a text without any chess."));
    }

    [Theory]
    [InlineData("1. e4 e5 2. Ke3", "2. Ke3")]
    [InlineData("1. e4 Nf4", "1... Nf4")]
    public void A_move_that_is_not_possible_is_named(string text, string place) =>
        Assert.Equal(place, Assert.Throws<ChessException>(() => Pgn.Read(text)).Place);

    [Fact]
    public void A_threat_shown_by_passing_ends_only_its_own_variation()
    {
        var game = Pgn.Read("1. e4 e5 (1... -- 2. d4 d5) 2. Nf3 $1 Nc6 *");

        Assert.Equal(["1. e4", "1... e5", "2. Nf3!", "2... Nc6"], Line(game.Start).Skip(1).Select(point => point.Label));
    }

    [Fact]
    public void A_game_may_start_in_the_middle() =>
        Assert.Equal("40... Kg7", Line(Pgn.Read("[SetUp \"1\"]\n[FEN \"6k1/8/8/8/8/8/8/K7 b - - 0 40\"]\n\n40... Kg7 *").Start).Last().Label);

    [Theory]
    [InlineData("1. e4 e5 (1... c5) 2. Nf3", new[] { 0 }, "Mine", "1. e4 {Mine} e5 (1... c5) 2. Nf3")]
    [InlineData("1. e4 e5 (1... c5) 2. Nf3", new[] { 0, 1 }, "a {b} \n c", "1. e4 e5 (1... c5 {a (b) c}) 2. Nf3")]
    [InlineData("1.e4!? $10 e5", new[] { 0 }, "Mine", "1.e4!? $10 {Mine} e5")]
    [InlineData("1. e4 {Old [%cal Ge2e4]} {older} e5", new[] { 0 }, "New", "1. e4 {[%cal Ge2e4] New}  e5")]
    [InlineData("1. e4 {Old} e5", new[] { 0 }, "", "1. e4  e5")]
    [InlineData("1. e4 {[%clk 1]} e5", new[] { 0 }, "", "1. e4 {[%clk 1]} e5")]
    [InlineData("[White \"A\"]\n\n1. e4 e5", new int[0], "An opening", "[White \"A\"]\n\n{An opening} 1. e4 e5")]
    public void A_note_on_a_position_is_written_into_the_game(string text, int[] path, string comment, string expected)
    {
        var written = Pgn.Annotate(text, Pgn.Read(text).Start.Follow(path), comment);

        Assert.Equal(expected, written);
        Assert.Equal(comment.Length > 0 && !comment.Contains('{', StringComparison.Ordinal) ? comment : Pgn.Read(written).Start.Follow(path).Comment, Pgn.Read(written).Start.Follow(path).Comment);
    }

    [Fact]
    public void Every_position_of_a_game_can_be_annotated_one_after_the_other()
    {
        var text = Opera;
        var paths = Everything(Pgn.Read(text).Start).Select(point => point.Path()).ToList();
        foreach (var (path, index) in paths.Select((path, index) => (path, index)))
        {
            text = Pgn.Annotate(text, Pgn.Read(text).Start.Follow(path), $"Note {index}");
        }

        var game = Pgn.Read(text);
        Assert.Equal(1 + 33 + 4, paths.Count);
        Assert.All(paths.Select((path, index) => (path, index)), place => Assert.Equal($"Note {place.index}", game.Start.Follow(place.path).Comment));
        Assert.Equal(Everything(Pgn.Read(Opera).Start).Select(point => point.Label), Everything(game.Start).Select(point => point.Label));
        Assert.Contains("[%cal Gg4f3]", text, StringComparison.Ordinal);
    }

    [Fact]
    public void One_game_becomes_one_note_and_many_become_a_topic()
    {
        using var disk = new TestDisk();
        var notebook = disk.OpenNotebook();

        var one = ChessNotes.Import(notebook, Opera.ReplaceLineEndings("\r\n"), "My file");
        Assert.Equal(("Paul Morphy", "Paris Opera · 1858 · 1-0", 1), (one.Start!.Name, one.Start.Description, one.Added));
        Assert.Equal(["chess"], one.Start.Tags);
        Assert.Equal([Opera], ChessNotes.GamesIn(disk.OpenNotebook().Find(one.Start.Id)!.Text));
        Assert.Equal("#chess", one.Start.Words);

        var many = ChessNotes.Import(notebook, $"{Opera}\n\n[White \"Anna\"]\n[Black \"Ben\"]\n[Date \"1999.??.??\"]\n1. e4 e5 *\n\n[Event \"Broken\"]\n1. e5 *\n\n[White \"Chapter 2\"]\n1. d4 *", "My file");
        Assert.Equal(("My file", 2, 1), (many.Start!.Name, many.Added, many.Doubles));
        Assert.Equal(["1. e5"], many.Problems);
        var anna = Assert.Single(notebook.All, note => note.Name == "Anna – Ben");
        Assert.Equal("1999", anna.Description);
        Assert.Equal(many.Start.Id, Assert.Single(anna.Links).To);

        Assert.Equal((0, 4), (ChessNotes.Import(notebook, string.Join("\n\n", notebook.All.SelectMany(note => ChessNotes.GamesIn(note.Text))), "Again").Added, notebook.All.Count));
    }

    private static IEnumerable<GamePoint> Line(GamePoint? start)
    {
        for (var point = start; point is not null; point = point.Next.Count > 0 ? point.Next[0] : null)
        {
            yield return point;
        }
    }

    private static IEnumerable<GamePoint> Everything(GamePoint point) => point.Next.SelectMany(Everything).Prepend(point);

    private static int Count(Position position, int depth) => depth == 1 ? position.Moves.Count : position.Moves.Sum(move => Count(position.Play(move), depth - 1));
}
