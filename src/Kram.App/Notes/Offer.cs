namespace Kram.App.Notes;

// Something that can be written at the caret. Writing it may first create what it leads to.
public sealed record Offer(string Name, Func<string> Write)
{
    // Lists and screen readers show this.
    public override string ToString() => this.Name;
}
