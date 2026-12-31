namespace Kram.App.Foundation;

public sealed record Option<T>(string Name, T Value)
{
    // Lists and screen readers show this.
    public override string ToString() => this.Name;
}
