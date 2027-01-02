using Kram.App.Foundation;

namespace Kram.App.Extras;

public sealed record ExtraRow(IExtra Extra, bool IsOn)
{
    public string Needed => Texts.Format("extra.needed", this.Extra.Name);
}
