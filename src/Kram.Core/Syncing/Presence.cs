namespace Kram.Core.Syncing;

// What is known about a device since Kram was opened. Changes is how many changes of this device it has seen.
internal sealed record Presence(DateTimeOffset HeardAt, DateTimeOffset TriedAt, DateTimeOffset SyncedAt, long Changes, SyncProblem? Problem);
