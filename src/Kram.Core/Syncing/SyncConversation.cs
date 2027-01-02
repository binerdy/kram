using Kram.Core.Foundation.Networking;

namespace Kram.Core.Syncing;

// Brings two linked devices to the same state. The caller puts everything together, so the two can never come to different results.
internal sealed class SyncConversation(SecureChannel channel, LinkedDevice device, string myId, string myName, DeviceList devices, SharedNotes notes, IOwner owner)
{
    private const int SpokenProtocol = 2;
    private const int ItemsAtOnce = 50;

    private readonly AgreedTexts agreed = devices.AgreedWith(device.Id);
    private int round;

    // True if this device learned something new.
    public async Task<bool> CallAsync(CancellationToken cancellation)
    {
        if (await this.PrepareAsync(cancellation).ConfigureAwait(false) is not var (stock, plan))
        {
            return false;
        }

        var hasNews = false;
        foreach (var steps in plan.Steps.Chunk(ItemsAtOnce))
        {
            hasNews |= await this.TakeAsync(steps, stock, cancellation).ConfigureAwait(false);
        }

        await channel.SendAsync(Array.Empty<PlannedStep>(), cancellation).ConfigureAwait(false);
        return hasNews;
    }

    public async Task<bool> AnswerAsync(CancellationToken cancellation)
    {
        if (await this.PrepareAsync(cancellation).ConfigureAwait(false) is not var (stock, _))
        {
            return false;
        }

        var hasNews = false;
        while (await channel.ReceiveAsync<PlannedStep[]>(cancellation).ConfigureAwait(false) is { Length: > 0 } steps)
        {
            var texts = steps.Select(step => new AskedTexts(
                step.NeedsTheirText ? stock.TextOf(step.Key) : null,
                step.NeedsTheirAgreement ? this.agreed.Find(step.Key)?.Text : null)).ToArray();
            await channel.SendAsync(texts, cancellation).ConfigureAwait(false);

            var changes = await channel.ReceiveAsync<Change[]>(cancellation).ConfigureAwait(false);
            var refused = await owner.RunAsync(() => notes.Apply(changes)).ConfigureAwait(false);
            await channel.SendAsync(refused.ToArray(), cancellation).ConfigureAwait(false);
            this.Agree(await channel.ReceiveAsync<Agreement[]>(cancellation).ConfigureAwait(false));
            hasNews |= refused.Count < changes.Length;
        }

        return hasNews;
    }

    // Null if both already have the same.
    private async Task<(Stock Stock, SyncPlan Plan)?> PrepareAsync(CancellationToken cancellation)
    {
        var stock = await owner.RunAsync(notes.TakeStock).ConfigureAwait(false);
        var mine = new Greeting(SpokenProtocol, myId, myName, device.Round, stock.MarkOfAll(), stock.IsSettled(this.agreed));
        await channel.SendAsync(mine, cancellation).ConfigureAwait(false);
        var theirs = await channel.ReceiveAsync<Greeting>(cancellation).ConfigureAwait(false);
        if (theirs.Protocol != SpokenProtocol)
        {
            throw new SyncException(SyncProblem.OtherVersion);
        }

        if (theirs.Id != device.Id)
        {
            throw new InvalidDataException("Another device answered than expected.");
        }

        this.round = Math.Max(mine.Round, theirs.Round) + 1;
        var known = devices.Find(device.Id) ?? throw new SyncException(SyncProblem.Refused);
        devices.Keep(known with { Name = theirs.Name, Round = this.round });
        if (mine.IsSettled && theirs.IsSettled && mine.MarkOfAll == theirs.MarkOfAll)
        {
            return null;
        }

        var rows = stock.List(this.agreed);
        var sending = channel.SendAsync(rows, cancellation);
        var plan = new SyncPlan(rows, await channel.ReceiveAsync<InventoryRow[]>(cancellation).ConfigureAwait(false));
        await sending.ConfigureAwait(false);
        this.Agree([.. plan.Same.Select(key => new Agreement(key, stock.TextOf(key))), .. plan.Gone.Select(key => new Agreement(key, null))]);
        await owner.RunAsync(() => notes.Learn(plan.DeletedThere)).ConfigureAwait(false);
        return (stock, plan);
    }

    private async Task<bool> TakeAsync(PlannedStep[] steps, Stock stock, CancellationToken cancellation)
    {
        await channel.SendAsync(steps, cancellation).ConfigureAwait(false);
        var texts = await channel.ReceiveAsync<AskedTexts[]>(cancellation).ConfigureAwait(false);
        var results = steps.Zip(texts, (step, asked) => this.Settle(step, stock.TextOf(step.Key), asked)).ToList();

        // The other device goes first: if the connection breaks now, its result already contains everything from here.
        await channel.SendAsync(results.Select(result => result.There).OfType<Change>(), cancellation).ConfigureAwait(false);
        var refusedThere = (await channel.ReceiveAsync<ItemKey[]>(cancellation).ConfigureAwait(false)).ToHashSet();
        var accepted = results.Where(result => !refusedThere.Contains(result.Key)).ToList();
        var changes = accepted.Select(result => result.Here).OfType<Change>().ToList();
        var refusedHere = await owner.RunAsync(() => notes.Apply(changes)).ConfigureAwait(false);

        Agreement[] agreements = [.. accepted.SelectMany(result => result.Agree(!refusedHere.Contains(result.Key)))];
        await channel.SendAsync(agreements, cancellation).ConfigureAwait(false);
        this.Agree(agreements);
        return refusedHere.Count < changes.Count;
    }

    private SettledStep Settle(PlannedStep step, string? mine, AskedTexts asked) => step.Step switch
    {
        SyncStep.TakeTheirs => new SettledStep(step, mine, asked.Text),
        SyncStep.GiveMine => new SettledStep(step, mine, mine),
        SyncStep.RemoveMine or SyncStep.RemoveTheirs => new SettledStep(step, mine, null),
        SyncStep.TakeTheirsAndAsk => new SettledStep(step, mine, asked.Text, SharedNotes.AskAbout(step.Key, myName, null)),
        SyncStep.GiveMineAndAsk => new SettledStep(step, mine, mine, SharedNotes.AskAbout(step.Key, device.Name, null)),
        _ => this.Combine(step, mine!, asked),
    };

    private SettledStep Combine(PlannedStep step, string mine, AskedTexts asked)
    {
        var before = step.NeedsTheirAgreement ? asked.Common : this.agreed.Find(step.Key)?.Text;
        var combined = notes.Combine(step.Key, step.HasAgreement ? before : null, mine, asked.Text!);
        var writer = combined.IsLeftOverMine ? myName : device.Name;
        return new SettledStep(step, mine, combined.Text, combined.LeftOver is { } text ? SharedNotes.AskAbout(step.Key, writer, text) : null);
    }

    private void Agree(IReadOnlyList<Agreement> agreements)
    {
        foreach (var agreement in agreements)
        {
            this.agreed.Note(agreement, this.round);
        }
    }

    private sealed record Greeting(int Protocol, string Id, string Name, int Round, string MarkOfAll, bool IsSettled);

    private sealed record AskedTexts(string? Text, string? Common);
}
