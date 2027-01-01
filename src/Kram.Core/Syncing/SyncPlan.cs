using Kram.Core.Syncing.Shelves;

namespace Kram.Core.Syncing;

// Compares what two devices have and decides what has to happen, before any content travels.
internal sealed class SyncPlan
{
    private readonly Dictionary<ItemKey, InventoryRow> mine;
    private readonly Dictionary<ItemKey, InventoryRow> theirs;
    private readonly HashSet<string> disputed;

    public SyncPlan(IEnumerable<InventoryRow> mine, IEnumerable<InventoryRow> theirs)
    {
        this.mine = mine.ToDictionary(row => row.Key);
        this.theirs = theirs.ToDictionary(row => row.Key);
        var pairs = this.mine.Keys.Union(this.theirs.Keys).Select(key => (Mine: Find(this.mine, key), Theirs: Find(this.theirs, key))).ToList();
        this.disputed = FindDisputed(pairs);
        this.Same = [.. pairs.Where(pair => pair.Mine.Exists && pair.Mine.Mark == pair.Theirs.Mark).Select(pair => pair.Mine.Key)];
        this.Gone = [.. pairs.Where(pair => !pair.Mine.Exists && !pair.Theirs.Exists).Select(pair => pair.Mine.Key)];
        this.DeletedThere = [.. pairs
            .Where(pair => !pair.Mine.Exists && !pair.Theirs.Exists && pair.Theirs.Deleted is { } marks && (pair.Mine.Deleted is null || marks.Except(pair.Mine.Deleted).Any()))
            .Select(pair => new Deletion(pair.Mine.Key, pair.Theirs.Deleted!))];
        this.Steps = [.. pairs.Where(pair => pair.Mine.Mark != pair.Theirs.Mark).Select(pair => this.Decide(pair.Mine, pair.Theirs))];
    }

    public IReadOnlyList<ItemKey> Same { get; }

    public IReadOnlyList<ItemKey> Gone { get; }

    public IReadOnlyList<Deletion> DeletedThere { get; }

    public IReadOnlyList<PlannedStep> Steps { get; }

    private static InventoryRow Find(Dictionary<ItemKey, InventoryRow> rows, ItemKey key) => rows.GetValueOrDefault(key) ?? InventoryRow.Nothing(key);

    // After a broken connection or a restored backup the two remember different agreements. Only the older one is certain.
    private static (string Mark, bool IsTheirs) AgreementOf(InventoryRow mine, InventoryRow theirs) =>
        mine.Agreed == theirs.Agreed || mine.Round <= theirs.Round ? (mine.Agreed, false) : (theirs.Agreed, true);

    // Notes that one side deleted while the other side changed them or their flashcards.
    private static HashSet<string> FindDisputed(List<(InventoryRow Mine, InventoryRow Theirs)> pairs)
    {
        var changedHere = NotesChangedIn(pairs.Where(pair => IsNews(pair.Mine, pair.Theirs, AgreementOf(pair.Mine, pair.Theirs).Mark)).Select(pair => pair.Mine));
        var changedThere = NotesChangedIn(pairs.Where(pair => IsNews(pair.Theirs, pair.Mine, AgreementOf(pair.Mine, pair.Theirs).Mark)).Select(pair => pair.Theirs));
        return [.. pairs
            .Where(pair => pair.Mine.Key.Kind == NoteShelf.Name)
            .Where(pair => (pair.Mine.Exists && pair.Theirs.IsDeleted && changedHere.Contains(pair.Mine.Key.Name))
                || (pair.Theirs.Exists && pair.Mine.IsDeleted && changedThere.Contains(pair.Mine.Key.Name)))
            .Select(pair => pair.Mine.Key.Name)];
    }

    // Whoever deleted something had seen exactly these texts.
    private static bool IsNews(InventoryRow there, InventoryRow other, string agreed) =>
        there.Exists && there.Mark != other.Mark && there.Mark != agreed && other.Deleted?.Contains(there.Mark) != true;

    private static HashSet<string> NotesChangedIn(IEnumerable<InventoryRow> changed) =>
        [.. changed.Select(row => row.Key.Kind == NoteShelf.Name ? row.Key.Name : row.NoteId).Where(note => note.Length > 0)];

    private PlannedStep Decide(InventoryRow mine, InventoryRow theirs)
    {
        var (agreed, isTheirs) = AgreementOf(mine, theirs);
        var step = (mine.Exists, theirs.Exists) switch
        {
            (true, true) when agreed.Length > 0 && mine.Mark == agreed => SyncStep.TakeTheirs,
            (true, true) when agreed.Length > 0 && theirs.Mark == agreed => SyncStep.GiveMine,
            (true, true) => SyncStep.Combine,
            (true, false) => this.DecideDeletion(mine, theirs, agreed, SyncStep.RemoveMine, SyncStep.GiveMine, SyncStep.GiveMineAndAsk),
            _ => this.DecideDeletion(theirs, mine, agreed, SyncStep.RemoveTheirs, SyncStep.TakeTheirs, SyncStep.TakeTheirsAndAsk),
        };
        return new PlannedStep(mine.Key, step, mine.Mark, theirs.Mark, agreed.Length > 0, isTheirs);
    }

    private SyncStep DecideDeletion(InventoryRow there, InventoryRow missing, string agreed, SyncStep remove, SyncStep keep, SyncStep ask)
    {
        if (!missing.IsDeleted)
        {
            return keep;
        }

        if (there.Key.Kind == NoteShelf.Name && this.disputed.Contains(there.Key.Name))
        {
            return ask;
        }

        return !IsNews(there, missing, agreed) && !this.disputed.Contains(there.NoteId) ? remove : keep;
    }
}
