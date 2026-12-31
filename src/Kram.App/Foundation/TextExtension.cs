namespace Kram.App.Foundation;

// Read once per view; changing the language builds the views anew.
public sealed class TextExtension(string key)
{
    public string ProvideValue() => Texts.Get(key);
}
