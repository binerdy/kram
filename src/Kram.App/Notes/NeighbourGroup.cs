using Kram.Core.Links;

namespace Kram.App.Notes;

public sealed record NeighbourGroup(string Name, IReadOnlyList<Neighbour> Members);
