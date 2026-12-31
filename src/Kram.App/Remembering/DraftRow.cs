using CommunityToolkit.Mvvm.ComponentModel;
using Kram.Core.Remembering;

namespace Kram.App.Remembering;

// A card that is being written or checked. Known is null as long as it is not in the box yet.
public sealed partial class DraftRow : ObservableObject
{
    public DraftRow(CardDraft draft, Flashcard? known = null)
    {
        this.Question = draft.Question;
        this.Solution = draft.Solution;
        this.Known = known;
    }

    public Flashcard? Known { get; }

    [ObservableProperty]
    public partial string Question { get; set; }

    [ObservableProperty]
    public partial string Solution { get; set; }

    public bool IsComplete => this.Question.Trim().Length > 0 && this.Solution.Trim().Length > 0;

    public CardDraft ToDraft() => new(this.Question, this.Solution);
}
