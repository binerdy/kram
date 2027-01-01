namespace Kram.Core.Syncing;

// UsesTheirAgreement tells on which side the text lies that both had last.
internal sealed record PlannedStep(ItemKey Key, SyncStep Step, string Mine, string Theirs, bool HasAgreement, bool UsesTheirAgreement)
{
    public bool NeedsTheirText => this.Step is SyncStep.TakeTheirs or SyncStep.TakeTheirsAndAsk or SyncStep.Combine;

    public bool NeedsTheirAgreement => this.Step == SyncStep.Combine && this.HasAgreement && this.UsesTheirAgreement;
}
