namespace Kram.Core.Syncing;

internal enum SyncStep
{
    TakeTheirs,
    GiveMine,
    Combine,
    RemoveMine,
    RemoveTheirs,

    // Deleted on one side while the other went on with it: it stays, and the person decides.
    TakeTheirsAndAsk,
    GiveMineAndAsk,
}
