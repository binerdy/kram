using CommunityToolkit.Mvvm.ComponentModel;

namespace Kram.App.Notes;

// Appears while writing and offers what fits to the characters before the caret.
public sealed partial class Picker(params Func<string, Offers?>[] sources) : ObservableObject
{
    private int start;
    private int end;
    private int dismissed = -1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    public partial IReadOnlyList<Offer> Choices { get; private set; } = [];

    [ObservableProperty]
    public partial Offer? Chosen { get; set; }

    public bool IsOpen => this.Choices.Count > 0;

    public void Follow(string text, int caret)
    {
        this.end = Math.Clamp(caret, 0, text.Length);
        var before = text[..this.end];
        var offers = sources.Select(find => find(before)).FirstOrDefault(found => found is not null);
        this.start = offers?.Start ?? -1;
        if (this.start != this.dismissed)
        {
            this.dismissed = -1;
        }

        if (offers is null || this.start == this.dismissed)
        {
            this.Close();
            return;
        }

        this.Choices = offers.Choices;
        this.Chosen = offers.HasFavourite && this.IsOpen ? this.Choices[0] : null;
    }

    public void Move(int steps)
    {
        var index = this.Choices.ToList().IndexOf(this.Chosen!) + steps;
        this.Chosen = this.Choices[(index + this.Choices.Count) % this.Choices.Count];
    }

    // The text with the chosen in it, and where to go on writing.
    public (string Text, int Caret) Insert(string text)
    {
        var written = this.Chosen!.Write();
        var rest = text[this.end..];
        var changed = text[..this.start] + written + (written[^1] == ' ' && rest is [' ', ..] ? rest[1..] : rest);
        this.Close();
        return (changed, this.start + written.Length);
    }

    // Stays closed while the person goes on writing at the same place.
    public void Dismiss()
    {
        this.dismissed = this.start;
        this.Close();
    }

    private void Close()
    {
        this.Choices = [];
        this.Chosen = null;
    }
}
