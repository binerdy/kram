using Avalonia.Controls.Templates;
using Kram.App.Extras;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.App.Chess;

public sealed class ChessExtra : IExtra
{
    public string Id => "chess";

    public string Name => Texts.Get("chess.name");

    public string Help => Texts.Get("chess.help");

    public IReadOnlyList<string> Languages { get; } = [ChessNotes.Language, ChessCard.Language];

    public IEnumerable<IDataTemplate> Views { get; } =
    [
        new FuncDataTemplate<ImportPage>((_, _) => new ImportView()),
        new FuncDataTemplate<QuizPage>((_, _) => new QuizView()),
        new FuncDataTemplate<NoteGames>((_, _) => new NoteGamesView()),
        new FuncDataTemplate<BoardTask>((_, _) => new BoardTaskView()),
    ];

    public string StartName => Texts.Get("chess.import");

    public void Start(Workspace workspace) => workspace.Navigator.Go(new ImportPage(workspace));

    public NotePart ShowIn(NoteReader reader) => new NoteGames(reader);

    public CardTask? Ask(Flashcard card) => ChessCard.Read(card) is { } position ? new BoardTask(position) : null;
}
