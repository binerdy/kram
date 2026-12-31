using Kram.Core.Notes;

namespace Kram.Core.Links;

// Link is null if the text only mentions the other note, or if the other note made the link.
public sealed record Neighbour(Note Note, Side Side, string Reason, Link? Link);
