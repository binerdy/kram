using System.Globalization;
using Kram.Core.Chess;
using Kram.Core.Foundation.Texts;

namespace Kram.Core.Notes;

// A chess game is a part of a note, as the plain text that every chess program can read.
public static class ChessNotes
{
    private const string Language = "pgn";
    private const string Tag = "#chess";
    private const int YearLength = 4;

    public static IReadOnlyList<string> GamesIn(string text) => [.. FencedText.Find(text, Language)];

    // Without the ones that cannot be read. Their notes say so themselves.
    public static IEnumerable<NoteGame> ReadGames(Note note)
    {
        foreach (var text in GamesIn(note.Text))
        {
            ChessGame game;
            try
            {
                game = Pgn.Read(text);
            }
            catch (ChessException)
            {
                continue;
            }

            yield return new NoteGame(note.Id, game);
        }
    }

    public static string WithoutGames(string text) => FencedText.Without(text, Language);

    // Games that are here already are left out. Several at once become parts of one topic.
    public static ChessImport Import(Notebook notebook, string text, string topic)
    {
        var known = notebook.All.SelectMany(note => GamesIn(note.Text)).ToHashSet();
        var (notes, problems, doubles) = (new List<Note>(), new List<string>(), 0);
        foreach (var game in Pgn.Split(text.ReplaceLineEndings("\n")))
        {
            try
            {
                var note = Describe(Pgn.Read(game), game);
                if (known.Add(GamesIn(note.Text)[0]))
                {
                    notes.Add(note);
                }
                else
                {
                    doubles++;
                }
            }
            catch (ChessException problem)
            {
                problems.Add(problem.Place);
            }
        }

        return new ChessImport(notes.Count > 1 ? SaveAsTopic(notebook, notes, topic) : notes.Select(notebook.Save).FirstOrDefault(), notes.Count, doubles, problems);
    }

    private static Note SaveAsTopic(Notebook notebook, List<Note> games, string name)
    {
        var topic = notebook.All.FirstOrDefault(note => note.Name == name) ?? notebook.Save(new Note { Name = name, Text = Tag });
        notebook.SaveAll(games.Select(game => game.LinkTo(new Link(LinkKind.PartOf, topic.Id, topic.Name))));
        return topic;
    }

    private static Note Describe(ChessGame game, string text)
    {
        var (white, black, occasion) = (game.Get("White"), game.Get("Black"), game.Get("Event"));
        var players = string.Join(" – ", new[] { white, black }.Where(player => player.Length > 0));
        var chapter = game.Get("ChapterName");
        var year = game.Get("Date") is { Length: >= YearLength } date && int.TryParse(date[..YearLength], CultureInfo.InvariantCulture, out _) ? date[..YearLength] : string.Empty;
        string[] names = [chapter, players, occasion, game.Get("Opening"), "Chess"];
        var name = names.First(known => known.Length > 0);
        string[] details = [players, occasion, game.Get("Opening"), year, game.Get("Result").Trim('*')];
        return new Note
        {
            Name = name,
            Description = string.Join(" · ", details.Where(detail => detail.Length > 0 && detail != name)),
            Text = $"{FencedText.Print(Language, text)}\n\n{Tag}",
        };
    }
}
