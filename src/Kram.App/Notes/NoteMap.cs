using Kram.Core.Links;

namespace Kram.App.Notes;

// One note in the middle and its neighbours around it: what it is part of above, what it rests on below.
public sealed record NoteMap(string Name, IReadOnlyList<NeighbourGroup> Above, IReadOnlyList<NeighbourGroup> Below, IReadOnlyList<NeighbourGroup> Left, IReadOnlyList<NeighbourGroup> Right)
{
    public bool HasAbove => this.Above.Count > 0;

    public bool HasBelow => this.Below.Count > 0;

    public bool HasLeft => this.Left.Count > 0;

    public bool HasRight => this.Right.Count > 0;

    public static NoteMap Draw(string name, IReadOnlyList<Neighbour> neighbours)
    {
        IReadOnlyList<NeighbourGroup> Gather(params Side[] sides) =>
            [.. from side in sides
                let members = neighbours.Where(neighbour => neighbour.Side == side).ToList()
                where members.Count > 0
                select new NeighbourGroup(LinkWords.NameOf(side), members)];

        return new NoteMap(
            name,
            Gather(Side.PartOf, Side.BasisFor),
            Gather(Side.BuildsOn, Side.Contains),
            Gather(Side.Contradicts),
            Gather(Side.Related, Side.ComesFrom, Side.LearnedHere));
    }
}
