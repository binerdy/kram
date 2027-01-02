using System.Buffers;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using Kram.App.Foundation;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// Appears while writing: after "@" or "[[" it offers notes, and the chosen one becomes a link in the text.
public sealed partial class LinkPicker(Notebook notebook) : ObservableObject
{
    private const int MostChoices = 7;

    private static readonly SearchValues<char> EndsOfSentences = SearchValues.Create(".,;:!?");

    private int start;
    private int end;
    private int dismissed = -1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    public partial IReadOnlyList<Option<Note>> Choices { get; private set; } = [];

    [ObservableProperty]
    public partial Option<Note>? Chosen { get; set; }

    public bool IsOpen => this.Choices.Count > 0;

    public void Follow(string text, int caret, string ownId)
    {
        this.end = Math.Clamp(caret, 0, text.Length);
        var wish = WishPattern().Match(text, 0, this.end);
        this.start = wish.Success ? wish.Index : -1;
        if (this.start != this.dismissed)
        {
            this.dismissed = -1;
        }

        if (!wish.Success || this.start == this.dismissed)
        {
            this.Close();
            return;
        }

        var typed = wish.Groups["name"].Value;
        var isSurelyALink = wish.Groups["sign"].Value == "[[" || SourceLine.IsAt(text, this.start);
        var found = NoteSearch.Find(notebook.All, typed).Where(note => note.Id != ownId).Take(MostChoices).Select(note => new Option<Note>(new NoteItem(note).Name, note)).ToList();
        var name = typed.Trim();
        var canBeNew = name.Length > 0 && (isSurelyALink || !name.AsSpan().ContainsAny(EndsOfSentences));
        this.Choices = canBeNew && found.TrueForAll(choice => !choice.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ? [.. found, new Option<Note>(Texts.Format("link.create", name), new Note { Name = name })]
            : found;

        // An "@" may be just text, and then Enter at the end of the line must not create a note.
        this.Chosen = (found.Count > 0 || isSurelyALink) && this.Choices.Count > 0 ? this.Choices[0] : null;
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

    // Stays closed while the person goes on writing at the same place.
    public void Dismiss()
    {
        this.dismissed = this.start;
        this.Close();
    }

    public void Close()
    {
        this.Choices = [];
        this.Chosen = null;
    }

    // The nearest sign before the caret. An "@" within a mail or web address is none.
    [GeneratedRegex(@"(?:(?<sign>\[\[)|(?<![\p{L}\p{N}._%+/-])(?<sign>@)(?!\s))(?<name>[^\[\]\n]*?)$", RegexOptions.RightToLeft)]
    private static partial Regex WishPattern();
}
