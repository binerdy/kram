namespace Kram.Core.Notes;

// Medium is in the person's own words: a book, a film, a course.
public sealed record SourceDetails(string Medium = "", string Author = "", string Year = "")
{
    public bool IsEmpty => this.Medium.Length + this.Author.Length + this.Year.Length == 0;

    public override string ToString() => string.Join(" · ", new[] { this.Medium, this.Author, this.Year }.Where(detail => detail.Length > 0));
}
