using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// Links the note in the middle to another one in three steps: which note, how they belong together, why.
public sealed partial class LinkForm : ObservableObject
{
    private const int MostTargets = 6;

    private readonly NoteReader reader;

    public LinkForm(NoteReader reader)
    {
        this.reader = reader;
        this.Kind = this.Kinds[0];
        this.Find();
    }

    public IReadOnlyList<Option<LinkKind>> Kinds { get; } = [.. Enum.GetValues<LinkKind>().Select(kind => new Option<LinkKind>(LinkWords.NameOf(kind), kind))];

    [ObservableProperty]
    public partial string Search { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<NoteItem> Targets { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NewName), nameof(CanCreate))]
    [NotifyCanExecuteChangedFor(nameof(LinkCommand))]
    public partial NoteItem? Target { get; set; }

    [ObservableProperty]
    public partial Option<LinkKind> Kind { get; set; }

    [ObservableProperty]
    public partial string Reason { get; set; } = string.Empty;

    public string NewName => Texts.Format("link.create", this.Search.Trim());

    public bool CanCreate => this.Search.Trim().Length > 0 && this.Targets.All(target => !target.Name.Equals(this.Search.Trim(), StringComparison.OrdinalIgnoreCase));

    private bool HasTarget => this.Target is not null;

    // Until something is typed, the notes that are close to this one are the best guess.
    public void Find()
    {
        var notes = this.Search.Trim().Length > 0 || this.reader.Close.Count == 0
            ? NoteSearch.Find(this.reader.Workspace.Open.Notebook.All, this.Search)
            : [.. this.reader.Close.Select(close => close.Note)];
        this.Targets = [.. notes.Where(note => note.Id != this.reader.Note.Id).Take(MostTargets).Select(note => new NoteItem(note))];
        this.Target = this.Search.Trim().Length > 0 && this.Targets is [var first, ..] ? first : null;
        this.OnPropertyChanged(nameof(this.NewName));
        this.OnPropertyChanged(nameof(this.CanCreate));
    }

    partial void OnSearchChanged(string value) => this.Find();

    [RelayCommand(CanExecute = nameof(HasTarget))]
    private void Link() => this.reader.LinkTo(this.Target!.Note, this.Kind.Value, this.Reason.Trim());

    [RelayCommand]
    private void Create() => this.reader.LinkTo(this.reader.Workspace.Open.Notebook.Save(new Note { Name = this.Search.Trim() }), this.Kind.Value, this.Reason.Trim());
}
