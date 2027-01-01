using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
        this.Picker = new LinkPicker(page.Workspace.Open.Notebook);
        this.Name = note.Name;
        this.Text = note.Text;
        this.Medium = note.Source?.Medium ?? string.Empty;
        this.Author = note.Source?.Author ?? string.Empty;
        this.Year = note.Source?.Year ?? string.Empty;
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

    public LinkPicker Picker { get; }

    public string Id => this.saved.Id;

    public bool IsNew => this.original.Id.Length == 0;

    public bool IsSource => this.original.Source is not null;

    [ObservableProperty]
    public partial string Name { get; set; }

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
        Text = this.Text.ReplaceLineEndings("\n").Trim('\n'),
        Source = this.IsSource ? new SourceDetails(this.Medium.Trim(), this.Author.Trim(), this.Year.Trim()) : null,
    };

    public void Save()
    {
        this.rest.Stop();
        var current = this.Current;
        var isWorthKeeping = current.Id.Length > 0 || current.Name.Length > 0 || (current.Text.Length > 0 && current.Text != this.original.Text);
        var isChanged = current.Name != this.saved.Name || current.Text != this.saved.Text || current.Source != this.saved.Source || current.Id.Length == 0;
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
        this.Medium = note.Source?.Medium ?? string.Empty;
        this.Author = note.Source?.Author ?? string.Empty;
        this.Year = note.Source?.Year ?? string.Empty;
        this.OnPropertyChanged(nameof(this.IsSource));
    }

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
