namespace Kram.Core.Syncing;

internal sealed record AgreedText(int Round, string Text)
{
    public string Mark { get; } = Foundation.Texts.Mark.Of(Text);
}
