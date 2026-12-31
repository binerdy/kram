using Kram.App.Foundation;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// Continues in a note that exists already instead of keeping two about the same thing.
public static class NoteJoin
{
    public static async Task AskAsync(NotesPage page, Note from, Note into)
    {
        var question = new Question { Title = Texts.Format("join.title", into.Name), Message = Texts.Format("join.help", from.Name, into.Name), Accept = Texts.Get("join.do") };
        if (await page.Workspace.Dialogs.AskAsync(question, CancellationToken.None))
        {
            page.ShowNothing();
            page.Edit(from.Id.Length > 0 ? page.Workspace.Open.Join(from.Id, into.Id) : page.Workspace.Open.Notebook.Save(into with { Text = $"{into.Text}\n\n{from.Text}".Trim('\n') }));
        }
    }
}
