using Kram.Core.Tidying;

namespace Kram.App.Notes;

public sealed record IdeaRow(LinkIdea Idea)
{
    public string Text => $"{LinkWords.NameOf(this.Idea.Kind)}: {this.Idea.Note.Name}";

    public string Reason => this.Idea.Reason;
}
