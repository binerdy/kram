using Kram.App.Foundation;
using Kram.App.Foundation.Markdown;
using Kram.Core.Notes;

namespace Kram.App.Notes;

public sealed record NoteItem(Note Note)
{
    private const int LongestExcerpt = 90;

    public string Id => this.Note.Id;

    public string Name => this.Note.Name.Length > 0 ? this.Note.Name : Texts.Get("note.unnamed");

    public string Detail
    {
        get
        {
            var source = this.Note.Source.IsEmpty ? LinkMarkdown.WithoutIds(string.Join(" · ", SourceLine.ReadAll(this.Note.Text))) : this.Note.Source.ToString();
            var text = new[] { this.Note.Description, source }.FirstOrDefault(known => known.Length > 0) ?? MarkdownReader.ReadPlain(ChessNotes.WithoutGames(this.Note.Text));
            return text[..Math.Min(text.Length, LongestExcerpt)];
        }
    }

    public override string ToString() => this.Name;
}
