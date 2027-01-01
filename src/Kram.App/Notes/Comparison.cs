using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Foundation.Merging;
using Kram.Core.Notes;

namespace Kram.App.Notes;

// Two devices changed the same place of a note. Both versions stand next to each other until the person decides.
public sealed partial class Comparison : ObservableObject
{
    private readonly Workspace workspace;
    private readonly OtherVersion version;
    private readonly Action<Note?> decided;
    private readonly Note note;

    // The note to go on with is null if the decision was to delete it.
    public Comparison(Workspace workspace, OtherVersion version, Action<Note?> decided)
    {
        this.workspace = workspace;
        this.version = version;
        this.decided = decided;
        this.note = workspace.Open.Notebook.Find(version.NoteId)!;
        if (version.Note is { } other)
        {
            var (mine, theirs) = TextComparison.Mark(this.note.Text, other.Text);
            this.Mine = new VersionSide(Texts.Get("compare.mine"), this.note, other, mine);
            this.Theirs = new VersionSide(Texts.Format("compare.theirs", version.Device), other, this.note, theirs);
        }
        else
        {
            this.Mine = new VersionSide(Texts.Get("compare.mine"), this.note, this.note, [new TextPart(this.note.Text, IsDifferent: false)]);
        }
    }

    public string NoteId => this.version.NoteId;

    public VersionSide Mine { get; }

    public VersionSide? Theirs { get; }

    public bool IsDeletion => this.version.IsDeletion;

    public string Title => Texts.Format(this.IsDeletion ? "compare.deletedTitle" : "compare.title", new NoteItem(this.note).Name);

    public string Help => Texts.Format(this.IsDeletion ? "compare.deletedHelp" : "compare.help", this.version.Device);

    // False once somebody decided on another device or the note changed.
    public bool IsCurrent => this.workspace.IsOpen && ReferenceEquals(this.workspace.Open.Notebook.Find(this.NoteId), this.note) && this.workspace.Open.Versions.All.Contains(this.version);

    [RelayCommand]
    private void KeepMine() => this.Decide(this.note);

    [RelayCommand]
    private void TakeTheirs() => this.Decide(this.version.Note is { } other ? this.workspace.Open.Notebook.Save(other with { Created = this.note.Created }) : null);

    [RelayCommand]
    private void KeepBoth() => this.Decide(this.workspace.Open.Notebook.Save(NoteMerge.KeepBoth(this.note, this.version.Note!)));

    private void Decide(Note? result)
    {
        if (result is null)
        {
            this.workspace.Open.Delete(this.NoteId);
        }
        else
        {
            this.workspace.Open.Versions.Delete(this.version.Id);
        }

        this.decided(result);
    }
}
