using Kram.App.Foundation;

namespace Kram.App.Frame;

public sealed record Section(string Name, string Icon, Type RootPage, Func<Page> Create)
{
    // Screen readers read this out.
    public override string ToString() => this.Name;
}
