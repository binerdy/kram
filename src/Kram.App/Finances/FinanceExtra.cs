using Avalonia.Controls.Templates;
using Kram.App.Extras;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.Core.Foundation.Texts;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.App.Finances;

// How the wealth of a person changes from year to year. Everything stands in one note.
public sealed class FinanceExtra : IExtra
{
    public const string Language = "finance";

    public string Id => "finance";

    public string Name => Texts.Get("finance.name");

    public string Help => Texts.Get("finance.help");

    public IReadOnlyList<string> Languages { get; } = [Language];

    public IEnumerable<IDataTemplate> Views { get; } = [new FuncDataTemplate<NoteFinances>((_, _) => new NoteFinancesView())];

    public string StartName => Texts.Get("finance.start");

    public void Start(Workspace workspace)
    {
        var notebook = workspace.Open.Notebook;
        var note = notebook.All.Where(note => FencedText.Find(note.Text, Language).Any()).OrderBy(note => note.Created).FirstOrDefault()
            ?? notebook.Save(new Note { Name = this.Name, Text = FencedText.Print(Language, string.Empty) });
        workspace.ShowNote(note.Id);
    }

    public NotePart ShowIn(NoteReader reader) => new NoteFinances(reader);

    public CardTask? Ask(Flashcard card) => null;
}
