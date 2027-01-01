using Kram.Core.Foundation.Texts;

namespace Kram.Core.Syncing;

// The result for one thing, and what has to change for it on each side.
internal sealed class SettledStep(PlannedStep step, string? mine, string? result, Change? question = null)
{
    public ItemKey Key => step.Key;

    public Change? Here => this.ChangeFrom(step.Mine);

    public Change? There => this.ChangeFrom(step.Theirs);

    // If the person went on writing here, both at least had what was here at the start.
    public IEnumerable<Agreement> Agree(bool isAppliedHere)
    {
        if (isAppliedHere)
        {
            yield return new Agreement(step.Key, result);
            if (question is not null)
            {
                yield return new Agreement(question.Key, question.Text);
            }
        }
        else if (step.Step is SyncStep.GiveMineAndAsk or SyncStep.Combine)
        {
            yield return new Agreement(step.Key, mine);
        }
    }

    private Change? ChangeFrom(string mark) => mark == Mark.Of(result) && question is null ? null : new Change(step.Key, mark, result, question);
}
