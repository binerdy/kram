using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.App.Remembering;

// The flashcards of one note, next to its text.
public sealed partial class NoteCards : ObservableObject
{
    private readonly Workspace workspace;
    private readonly string noteId;

    public NoteCards(Workspace workspace, Note note)
    {
        this.workspace = workspace;
        this.noteId = note.Id;
        this.List();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCards))]
    public partial IReadOnlyList<CardRow> Cards { get; private set; } = [];

    public ObservableCollection<DraftRow> Drafts { get; } = [];

    public bool HasCards => this.Cards.Count > 0;

    public bool CanUseModel => this.workspace.Models.CanWrite;

    // Practising a topic means everything beneath it as well.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanPractise))]
    public partial int Available { get; private set; }

    public bool CanPractise => this.Available > 0;

    private Note Note => this.workspace.Open.Notebook.Find(this.noteId)!;

    public void List()
    {
        var open = this.workspace.Open;
        this.Cards = [.. open.Cards.Of(this.noteId).Where(open.Extras.CanAsk).Select(card => new CardRow(card, this.Note, open.Plan.ProgressOf(card), open.Plan.Today))];
        var beneath = this.GatherBeneath();
        this.Available = open.Plan.Cards.Count(card => beneath.Contains(card.NoteId));
    }

    private HashSet<string> GatherBeneath() => [.. this.workspace.Open.Web.Beneath(this.noteId), this.noteId];

    [RelayCommand]
    private void Practise() => this.workspace.Navigator.Go(new StudyPage(this.workspace, this.workspace.Open.Plan.About(this.GatherBeneath())));

    [RelayCommand]
    private void Write() => this.Drafts.Add(new DraftRow(new CardDraft(string.Empty, string.Empty)));

    [RelayCommand]
    private Task DraftAsync() => this.workspace.Activity.RunAsync("model.cards", async cancellation =>
    {
        var drafts = await new CardDrafter(this.workspace.Models.Assistant).DraftAsync(this.Note, cancellation);
        foreach (var draft in drafts.Where(draft => this.Cards.All(card => card.Question != draft.Question)))
        {
            this.Drafts.Add(new DraftRow(draft));
        }

        if (this.Drafts.Count == 0)
        {
            this.workspace.Activity.Tell(Texts.Get("model.noCards"));
        }
    });

    [RelayCommand]
    private void Keep(DraftRow row)
    {
        if (!row.IsComplete)
        {
            this.workspace.Activity.Warn(Texts.Get("card.incomplete"));
            return;
        }

        if (row.Known is { } known)
        {
            this.workspace.Open.Cards.Change(known, row.ToDraft());
        }
        else
        {
            this.workspace.Open.Cards.Add(this.noteId, row.ToDraft());
        }

        this.Drafts.Remove(row);
        this.List();
    }

    [RelayCommand]
    private void Discard(DraftRow row) => this.Drafts.Remove(row);

    [RelayCommand]
    private void Edit(CardRow row)
    {
        if (this.Drafts.All(draft => draft.Known?.Id != row.Card.Id))
        {
            this.Drafts.Insert(0, new DraftRow(new CardDraft(row.Card.Question, row.Card.Solution), row.Card));
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(CardRow row)
    {
        var question = new Question { Title = Texts.Get("card.deleteTitle"), Message = row.Question, Accept = Texts.Get("delete"), IsDestructive = true };
        if (await this.workspace.Dialogs.AskAsync(question, CancellationToken.None))
        {
            this.workspace.Open.Cards.Delete(row.Card.Id);
            this.List();
        }
    }
}
