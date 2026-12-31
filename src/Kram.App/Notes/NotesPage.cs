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
    [NotifyPropertyChangedFor(nameof(HasNothingOpen))]
    public partial ObservableObject? Pane { get; private set; }

    public bool HasNothingOpen => this.Pane is null;

    public bool IsEmpty => this.Items.Count == 0;

    public bool CanGoBack => this.visited.Count > 0;

    public override void Refresh() => this.List();

    public override void Leave() => this.SaveEditor();

    // Puts a note in the middle.
    public void Show(string id)
    {
        this.SaveEditor();
        if (this.Pane is NoteReader reader && reader.Note.Id != id)
        {
            this.visited.Push(reader.Note.Id);
        }

        this.Read(id);
    }

    public void Edit(Note note)
    {
        this.SaveEditor();
        this.Pane = new NoteEditor(this, note);
    }

    public void ShowNothing()
    {
        this.Pane = null;
        this.List();
    }

    [RelayCommand]
    private void NewThought() => this.Edit(new Note { Name = this.IsEmpty ? this.Search.Trim() : string.Empty });

    [RelayCommand]
    private void NewSource() => this.Edit(new Note { Name = this.IsEmpty ? this.Search.Trim() : string.Empty, Source = new SourceDetails() });

    [RelayCommand]
    private void Back()
    {
        this.SaveEditor();
        while (this.visited.TryPop(out var id))
        {
            if (workspace.Open.Notebook.Find(id) is not null)
            {
                this.Read(id);
                return;
            }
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

    private void SaveEditor() => (this.Pane as NoteEditor)?.Save();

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
    }
}
