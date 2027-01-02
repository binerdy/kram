namespace Kram.Core.Notes;

// Start is where to begin reading: the only new game, or the topic that holds all of them.
public sealed record ChessImport(Note? Start, int Added, int Doubles, IReadOnlyList<string> Problems);
