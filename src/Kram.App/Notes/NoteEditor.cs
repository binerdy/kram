using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.Core.Notes;
using Kram.Core.Tidying;

namespace Kram.App.Notes;

public sealed partial class NoteEditor : ObservableObject
{
    private const int MostClose = 4;

    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(1.5);

    private readonly NotesPage page;
    private readonly DispatcherTimer rest;
    private Note original;
    private Note saved;
    private CancellationTokenSource? looking;

    public NoteEditor(NotesPage page, Note note)
    {
        this.page = page;
        this.original = note;
        this.saved = note;
        var notebook = page.Workspace.Open.Notebook;
        this.Picker = new Picker(before => TagOffers.Find(notebook, before, this.Id), before => LinkOffers.Find(notebook, before, this.Id));
        this.Name = note.Name;
        this.Kind = this.Kinds.First(kind => kind.Value == note.Kind);
        this.Description = note.Description;
        this.Text = note.Text;
        this.Medium = note.Source.Medium;
        this.Author = note.Source.Author;
        this.Year = note.Source.Year;
        this.rest = new DispatcherTimer { Interval = Pause };
        this.rest.Tick += (_, _) => this.Rest();
        this.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName is not nameof(this.Close) and not nameof(this.HasClose))
            {
                this.rest.Stop();
                this.rest.Start();
            }
        };
    }

    public Picker Picker { get; }

    public IReadOnlyList<Option<NoteKind>> Kinds { get; } = [.. Enum.GetValues<NoteKind>().Select(kind => new Option<NoteKind>(KindWords.NameOf(kind), kind))];

    public string Id => this.saved.Id;

    public bool IsNew => this.original.Id.Length == 0;

    public bool IsSource => this.Kind.Value == NoteKind.Source || !this.original.Source.IsEmpty;

    [ObservableProperty]
    public partial string Name { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSource))]
    public partial Option<NoteKind> Kind { get; set; }

    [ObservableProperty]
    public partial string Description { get; set; }

    [ObservableProperty]
    public partial string Text { get; set; }

    [ObservableProperty]
    public partial string Medium { get; set; }

    [ObservableProperty]
    public partial string Author { get; set; }

    [ObservableProperty]
    public partial string Year { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasClose))]
    public partial IReadOnlyList<CloseNote> Close { get; private set; } = [];

    public bool HasClose => this.Close.Count > 0;

    private Note Renamed => this.IsNew ? this.original with { Name = this.Name.Trim() } : this.original.Rename(this.Name.Trim());

    private Note Current => this.Renamed with
    {
        Id = this.saved.Id,
        Created = this.saved.Created,
        Changed = this.saved.Changed,
        Kind = this.Kind.Value,
        Description = this.Description.ReplaceLineEndings(" ").Trim(),
        Text = this.Text.ReplaceLineEndings("\n").Trim('\n'),
        Source = new SourceDetails(this.Medium.Trim(), this.Author.Trim(), this.Year.Trim()),
    };

    public void Save()
    {
        this.rest.Stop();
        var current = this.Current;
        var isWorthKeeping = current.Id.Length > 0 || current.Name.Length > 0 || current.Description.Length > 0 || (current.Text.Length > 0 && current.Text != this.original.Text);
        var isChanged = current.Id.Length == 0 || WhatIsWritten(current) != WhatIsWritten(this.saved);
        if (isWorthKeeping && isChanged)
        {
            this.saved = this.page.Workspace.Open.Notebook.Save(current);
        }
    }

    // The id comes from the first name, so a new note is not saved while only its name is being typed.
    public void SaveIfBegun()
    {
        if (this.saved.Id.Length > 0 || this.Text != this.original.Text)
        {
            this.Save();
        }
    }

    // Goes on with what came from another device. Text that is the same stays untouched, and so does the caret.
    public void Renew(Note note)
    {
        if (ReferenceEquals(note, this.saved))
        {
            return;
        }

        this.original = note;
        this.saved = note;
        if (this.Current.Text != note.Text)
        {
            this.Text = note.Text;
        }

        this.Name = note.Name;
        this.Kind = this.Kinds.First(kind => kind.Value == note.Kind);
        this.Description = note.Description;
        this.Medium = note.Source.Medium;
        this.Author = note.Source.Author;
        this.Year = note.Source.Year;
        this.OnPropertyChanged(nameof(this.IsSource));
    }

    private static (string Name, NoteKind Kind, string Description, string Text, SourceDetails Source) WhatIsWritten(Note note) =>
        (note.Name, note.Kind, note.Description, note.Text, note.Source);

    [RelayCommand]
    private void Finish()
    {
        this.Save();
        if (this.saved.Id.Length > 0)
        {
            this.page.Show(this.saved.Id);
        }
        else
        {
            this.page.ShowNothing();
        }
    }

    [RelayCommand]
    private Task ContinueThereAsync(CloseNote close)
    {
        this.Save();
        return NoteJoin.AskAsync(this.page, this.saved, close.Note);
    }

    private void Rest()
    {
        this.rest.Stop();
        this.SaveIfBegun();
        _ = this.LookForCloseNotesAsync();
    }

    private async Task LookForCloseNotesAsync()
    {
        if (this.looking is not null)
        {
            await this.looking.CancelAsync();
        }

        using var cancellation = new CancellationTokenSource();
        this.looking = cancellation;
        try
        {
            var linked = this.Current.Links.Select(link => link.To).Concat(LinkMarkdown.MentionedIn(this.Text)).ToHashSet();
            var close = await this.page.Workspace.Open.FindCloseAsync(this.Current, cancellation.Token);
            this.Close = [.. close.Where(other => !linked.Contains(other.Note.Id)).Take(MostClose)];
        }
        catch (OperationCanceledException)
        {
            // The person went on writing, so a newer search is on its way.
        }
        finally
        {
            if (this.looking == cancellation)
            {
                this.looking = null;
            }
        }
    }
}
