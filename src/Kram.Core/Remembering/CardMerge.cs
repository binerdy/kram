using Kram.Core.Foundation.Merging;

namespace Kram.Core.Remembering;

// A card is a few words that are quickly corrected, so a conflict is not worth a question: what was checked later counts.
public static class CardMerge
{
    public static Flashcard Combine(Flashcard? before, Flashcard mine, Flashcard theirs)
    {
        var (earlier, later) = mine.Checked > theirs.Checked ? (theirs, mine) : (mine, theirs);
        var common = before ?? earlier;
        var fields = new FieldMerge();
        return later with
        {
            NoteId = fields.Combine(common.NoteId, later.NoteId, earlier.NoteId).Mine,
            Question = fields.Combine(common.Question, later.Question, earlier.Question).Mine,
            Solution = fields.Combine(common.Solution, later.Solution, earlier.Solution).Mine,
        };
    }
}
