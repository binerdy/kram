using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Extras;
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

    public IReadOnlyList<Option<NoteKind?>> Kinds { get; } = [AnyKind, .. Enum.GetValues<NoteKind>().Select(kind => new Option<NoteKind?>(KindWords.NameOf(kind), kind))];

    [ObservableProperty]
    public partial Option<NoteKind?>? Kind { get; set; } = AnyKind;

    [ObservableProperty]
    public partial IReadOnlyList<Option<string>> Tags { get; private set; } = [AnyTag];

    [ObservableProperty]
    public partial Option<string>? Tag { get; set; } = AnyTag;

    [ObservableProperty]
    public partial bool HasFilters { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial ObservableCollection<NoteRow> Items { get; private set; } = [];

    [ObservableProperty]
    public partial NoteRow? Selected { get; set; }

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

    public IReadOnlyList<IExtra> Extras => [.. workspace.Open.Extras.Used];

    public string ToDecide => Texts.Format("compare.waiting", workspace.Open.ToDecide.Count);

    public bool HasToDecide => workspace.Open.ToDecide.Count > 0;

    public bool CanGoBack => this.visited.Count > 0 || this.Pane is Comparison || (this.IsNarrow && this.Pane is not null);

    private static Option<NoteKind?> AnyKind => new(Texts.Get("notes.anyKind"), null);

    private static Option<string> AnyTag => new(Texts.Get("notes.anyTag"), string.Empty);

    private string WantedTag => this.Tag?.Value ?? string.Empty;

    // Who looks for something wants the best match first, wherever it belongs.
    private bool IsLooking => this.Search.Trim().Length > 0 || this.Kind?.Value is not null || this.WantedTag.Length > 0;

    public override void Refresh()
    {
        this.Renew();
        this.List();
        this.OnPropertyChanged(nameof(this.Extras));
    }

    public override void Save()
    {
        (this.Pane as NoteEditor)?.Save();
        (this.Pane as NoteReader)?.Save();
    }

    public override void Hold()
    {
        (this.Pane as NoteEditor)?.SaveIfBegun();
        (this.Pane as NoteReader)?.Save();
    }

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

    // Everything with this tag. Without room for both, the list takes the place of the note.
    public void ListTag(string tag)
    {
        this.Search = string.Empty;
        this.Kind = this.Kinds[0];
        this.Tag = this.Tags.FirstOrDefault(known => known.Value.Equals(tag, StringComparison.OrdinalIgnoreCase)) ?? this.Tags[0];
        if (this.IsNarrow && this.Pane is NoteReader reader)
        {
            this.visited.Push(reader.Note.Id);
            this.Pane = null;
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
    public void Fold(NoteRow topic)
    {
        topic.IsFolded = !topic.IsFolded;
        workspace.Open.Folded.Set(topic.Id, topic.IsFolded);
        var place = this.Items.IndexOf(topic) + 1;
        if (topic.IsFolded)
        {
            while (place < this.Items.Count && this.Items[place].Depth > topic.Depth)
            {
                this.Items.RemoveAt(place);
            }
        }
        else
        {
            foreach (var row in new NoteOutline(workspace.Open.Web, workspace.Open.Folded).ReadBeneath(topic))
            {
                this.Items.Insert(place++, row);
            }
        }
    }

    [RelayCommand]
    private void Decide() => this.Compare(workspace.Open.ToDecide[0].NoteId);

    [RelayCommand]
    private void NewThought() => this.Edit(new Note
    {
        Name = this.IsEmpty ? this.Search.Trim() : string.Empty,
        Kind = this.Kind?.Value ?? NoteKind.Thought,
        Text = this.WantedTag.Length > 0 ? $"#{this.WantedTag} " : string.Empty,
    });

    [RelayCommand]
    private void StartExtra(IExtra extra) => workspace.Navigator.Go(extra.Start(workspace));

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

    partial void OnKindChanged(Option<NoteKind?>? value) => this.ListAnew();

    partial void OnTagChanged(Option<string>? value) => this.ListAnew();

    partial void OnSelectedChanged(NoteRow? value)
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

    private void ListAnew()
    {
        if (!this.isFollowing)
        {
            this.List();
        }
    }

    private void List()
    {
        this.isFollowing = true;
        var before = this.Selected?.Place;
        var all = workspace.Open.Notebook.All;
        this.ListTags(all);
        this.Items = [.. this.IsLooking
            ? NoteSearch.Find(all.Where(this.IsWanted), this.Search).Select(note => new NoteRow(note, [], 0, isFolded: false))
            : new NoteOutline(workspace.Open.Web, workspace.Open.Folded).ReadAll(all)];
        this.Selected = this.Pane is NoteReader reader ? this.Items.Where(row => row.Id == reader.Note.Id).OrderByDescending(row => row.Place == before).FirstOrDefault() : null;
        this.isFollowing = false;
        this.OnPropertyChanged(nameof(this.ToDecide));
        this.OnPropertyChanged(nameof(this.HasToDecide));
    }

    private bool IsWanted(Note note) =>
        (this.Kind?.Value is not { } kind || note.Kind == kind) && (this.WantedTag.Length == 0 || NoteTags.Has(note, this.WantedTag));

    // The box forgets its choice when it gets new tags, so the choice is made again. A tag nobody uses any more is none.
    private void ListTags(IReadOnlyCollection<Note> all)
    {
        var wanted = this.Tag;
        IReadOnlyList<Option<string>> tags = [AnyTag, .. NoteTags.UsedIn(all).Order(StringComparer.CurrentCultureIgnoreCase).Select(tag => new Option<string>($"#{tag}", tag))];
        if (tags.Count != this.Tags.Count || tags.Except(this.Tags).Any())
        {
            this.Tags = tags;
            this.Tag = null;
            this.Tag = tags.FirstOrDefault(tag => tag == wanted) ?? tags[0];
        }

        this.HasFilters = tags.Count > 1 || this.Kind?.Value is not null || all.Any(note => note.Kind != NoteKind.Thought);
    }
}
