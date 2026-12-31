using CommunityToolkit.Mvvm.ComponentModel;
using Kram.App.Foundation;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// Appears while writing: after "[[" it offers notes, and the chosen one becomes a link in the text.
public sealed partial class LinkPicker(Notebook notebook) : ObservableObject
{
    private const string Start = "[[";
    private const int MostChoices = 7;

    private int start;
    private int end;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    public partial IReadOnlyList<Option<Note>> Choices { get; private set; } = [];

    [ObservableProperty]
    public partial Option<Note>? Chosen { get; set; }

    public bool IsOpen => this.Choices.Count > 0;

    public void Follow(string text, int caret, string ownId)
    {
        this.end = Math.Clamp(caret, 0, text.Length);
        this.start = text.LastIndexOf(Start, Math.Max(0, this.end - 1), StringComparison.Ordinal);
        var typed = this.start >= 0 && this.start + Start.Length <= this.end ? text[(this.start + Start.Length)..this.end] : null;
        if (typed is null || typed.AsSpan().ContainsAny("[]\n"))
        {
            this.Close();
            return;
        }

        var found = NoteSearch.Find(notebook.All, typed).Where(note => note.Id != ownId).Take(MostChoices).Select(note => new Option<Note>(new NoteItem(note).Name, note)).ToList();
        var name = typed.Trim();
        this.Choices = name.Length > 0 && found.TrueForAll(choice => !choice.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ? [.. found, new Option<Note>(Texts.Format("link.create", name), new Note { Name = name })]
            : found;
        this.Chosen = this.Choices.Count > 0 ? this.Choices[0] : null;
    }

    public void Move(int steps)
    {
        var index = this.Choices.ToList().IndexOf(this.Chosen!) + steps;
        this.Chosen = this.Choices[(index + this.Choices.Count) % this.Choices.Count];
    }

    // The text with the link in it, and where to go on writing. A note that does not exist yet is created.
    public (string Text, int Caret) Insert(string text)
    {
        var note = this.Chosen!.Value;
        var target = note.Id.Length > 0 ? note : notebook.Save(note);
        var link = LinkMarkdown.Print(target.Name, target.Id);
        var changed = $"{text[..this.start]}{link}{text[this.end..]}";
        var caret = this.start + link.Length;
        this.Close();
        return (changed, caret);
    }

    public void Close()
    {
        this.Choices = [];
        this.Chosen = null;
    }
}
