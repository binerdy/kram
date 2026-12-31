namespace Kram.Core.Notes;

// Medium is in the person's own words: a book, a film, a course.
public sealed record SourceDetails(string Medium = "", string Author = "", string Year = "");
