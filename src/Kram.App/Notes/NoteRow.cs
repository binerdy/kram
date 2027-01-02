using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;
using Kram.App.Foundation;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// A line in the list. A note that is part of two topics has two of them.
public sealed partial class NoteRow(Note note, IReadOnlyList<string> above, int beneath, bool isFolded) : ObservableObject
{
    private const int Step = 14;
    private const int MostSteps = 5;

    public string Id => note.Id;

    public string Name => new NoteItem(note).Name;

    public string Detail => field ??= new NoteItem(note).Detail;

    public bool HasDetail => this.Detail.Length > 0;

    public int Depth => above.Count;

    // The notes it stands beneath, from the outermost down to itself.
    public IReadOnlyList<string> Path { get; } = [.. above, note.Id];

    public string Place => string.Join('/', this.Path);

    public Thickness Indent => new(Step * Math.Min(this.Depth, MostSteps), 0, 0, 0);

    public int Beneath => beneath;

    public bool IsTopic => beneath > 0;

    public string FoldName => Texts.Format(this.IsFolded ? "notes.unfold" : "notes.fold", this.Name);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FoldName))]
    public partial bool IsFolded { get; set; } = isFolded;

    public override string ToString() => this.Name;
}
