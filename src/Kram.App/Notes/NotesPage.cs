using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// The list on the left, and next to it one note, either to read or to write.
public sealed partial class NotesPage(Workspace workspace) : Page
{
    private readonly Stack<string> visited = [];
    private bool isFollowing;

    public override string Title => Texts.Get("notes.title");

    public Workspace Workspace => workspace;

    [ObservableProperty]
    public partial string Search { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<NoteItem> Items { get; private set; } = [];

    [ObservableProperty]
    public partial NoteItem? Selected { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNothingOpen), nameof(ShowsList), nameof(ShowsPane), nameof(CanGoBack))]
    public partial ObservableObject? Pane { get; private set; }

    // Too little room for the list and a note next to each other, so only one of them is shown.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsList), nameof(ShowsPane), nameof(CanGoBack))]
    public partial bool IsNarrow { get; set; }

    public bool ShowsList => !this.IsNarrow || this.Pane is null;

    public bool ShowsPane => !this.IsNarrow || this.Pane is not null;

    public bool HasNothingOpen => this.Pane is null;

    public bool IsEmpty => this.Items.Count == 0;

    public string ToDecide => Texts.Format("compare.waiting", workspace.Open.ToDecide.Count);

    public bool HasToDecide => workspace.Open.ToDecide.Count > 0;

    public bool CanGoBack => this.visited.Count > 0 || this.Pane is Comparison || (this.IsNarrow && this.Pane is not null);

    public override void Refresh()
    {
        this.Renew();
        this.List();
    }

    public override void Save() => (this.Pane as NoteEditor)?.Save();

    public override void Hold() => (this.Pane as NoteEditor)?.SaveIfBegun();

    public override void Receive() => this.Refresh();

    public override bool GoBack()
    {
        var canGoBack = this.CanGoBack;
        this.Back();
        return canGoBack;
    }

    // Puts a note in the middle.
    public void Show(string id)
    {
        this.Save();
        if (this.Pane is NoteReader reader && reader.Note.Id != id)
        {
            this.visited.Push(reader.Note.Id);
        }

        this.Read(id);
    }

    public void Edit(Note note)
    {
        this.Save();
        this.Pane = new NoteEditor(this, note);
    }

    public void Compare(string noteId)
    {
        this.Save();
        if (workspace.Open.ToDecide.FirstOrDefault(version => version.NoteId == noteId) is { } version)
        {
            this.Pane = new Comparison(workspace, version, this.GoOn);
            this.List();
        }
    }

    public void ShowNothing()
    {
        this.visited.Clear();
        this.Pane = null;
        this.List();
    }

    [RelayCommand]
    private void Decide() => this.Compare(workspace.Open.ToDecide[0].NoteId);

    [RelayCommand]
    private void NewThought() => this.Edit(new Note { Name = this.IsEmpty ? this.Search.Trim() : string.Empty });

    [RelayCommand]
    private void NewSource() => this.Edit(new Note { Name = this.IsEmpty ? this.Search.Trim() : string.Empty, Source = new SourceDetails() });

    [RelayCommand]
    private void Back()
    {
        this.Save();
        if (this.Pane is NoteEditor { Id.Length: > 0 } editor)
        {
            this.Read(editor.Id);
            return;
        }

        if (this.Pane is Comparison comparison)
        {
            this.Read(comparison.NoteId);
            return;
        }

        while (this.visited.TryPop(out var id))
        {
            if (workspace.Open.Notebook.Find(id) is not null)
            {
                this.Read(id);
                return;
            }
        }

        if (this.IsNarrow)
        {
            this.ShowNothing();
        }

        this.OnPropertyChanged(nameof(this.CanGoBack));
    }

    partial void OnSearchChanged(string value) => this.List();

    partial void OnSelectedChanged(NoteItem? value)
    {
        if (!this.isFollowing && value is not null)
        {
            this.Show(value.Id);
        }
    }

    private void GoOn(Note? note)
    {
        if (note is null)
        {
            this.ShowNothing();
        }
        else
        {
            this.Read(note.Id);
        }
    }

    // What is open may have changed or gone on another device.
    private void Renew()
    {
        var id = (this.Pane as NoteReader)?.Note.Id ?? (this.Pane as NoteEditor)?.Id ?? (this.Pane as Comparison)?.NoteId;
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        if (workspace.Open.Notebook.Find(id) is not { } note)
        {
            this.Pane = null;
            return;
        }

        switch (this.Pane)
        {
            case NoteReader reader:
                reader.Renew(note);
                break;
            case NoteEditor editor:
                editor.Renew(note);
                break;
            case Comparison { IsCurrent: false }:
                this.Read(id);
                break;
        }
    }

    private void Read(string id)
    {
        this.Pane = workspace.Open.Notebook.Find(id) is { } note ? new NoteReader(this, note) : null;
        this.OnPropertyChanged(nameof(this.CanGoBack));
        this.List();
    }

    private void List()
    {
        this.isFollowing = true;
        this.Items = [.. NoteSearch.Find(workspace.Open.Notebook.All, this.Search).Select(note => new NoteItem(note))];
        this.Selected = this.Pane is NoteReader reader ? this.Items.FirstOrDefault(item => item.Id == reader.Note.Id) : null;
        this.isFollowing = false;
        this.OnPropertyChanged(nameof(this.ToDecide));
        this.OnPropertyChanged(nameof(this.HasToDecide));
    }
}
