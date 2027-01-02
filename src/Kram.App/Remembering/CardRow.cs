using Kram.App.Foundation;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.App.Remembering;

public sealed record CardRow(Flashcard Card, Note Note, CardProgress? Progress, DateOnly Today)
{
    public string Question => ChessCard.WithoutPosition(this.Card.Question);

    public string Solution => this.Card.Solution;

    // The note says something else now, so somebody should look whether the card is still right.
    public bool IsOutdated => this.Note.Changed > this.Card.Checked.AddMinutes(1);

    public string Due => (this.Progress?.Due.DayNumber - this.Today.DayNumber) switch
    {
        null => Texts.Get("card.new"),
        <= 0 => Texts.Get("card.today"),
        1 => Texts.Get("card.tomorrow"),
        { } days => Texts.Format("card.inDays", days),
    };
}
