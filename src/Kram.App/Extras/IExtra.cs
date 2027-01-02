using Avalonia.Controls.Templates;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.Core.Remembering;

namespace Kram.App.Extras;

// Something a person can add to Kram or leave out. The rest of Kram knows an extra only by what stands here.
public interface IExtra
{
    string Id { get; }

    string Name { get; }

    string Help { get; }

    // What it keeps in notes and cards stands between "```" and one of these words.
    IReadOnlyList<string> Languages { get; }

    // How its pages, parts of notes and tasks look.
    IEnumerable<IDataTemplate> Views { get; }

    // What the button above the notes says that leads to its first page.
    string StartName { get; }

    Page Start(Workspace workspace);

    NotePart ShowIn(NoteReader reader);

    // Null if the card can be asked like any other.
    CardTask? Ask(Flashcard card);
}
