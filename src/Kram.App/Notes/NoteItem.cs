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
            var details = this.Note.Source is { } source
                ? string.Join(" · ", new[] { source.Medium, source.Author, source.Year }.Where(detail => detail.Length > 0))
                : LinkMarkdown.WithoutIds(string.Join(" · ", SourceLine.ReadAll(this.Note.Text)));
            var text = details.Length > 0 ? details : MarkdownReader.ReadPlain(this.Note.Text);
            return text[..Math.Min(text.Length, LongestExcerpt)];
        }
    }

    public override string ToString() => this.Name;
}
