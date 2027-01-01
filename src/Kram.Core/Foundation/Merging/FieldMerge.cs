namespace Kram.Core.Foundation.Merging;

// Puts single values together. What only one side changed wins; what both changed differently is a conflict.
public sealed class FieldMerge
{
    public bool IsConflict { get; private set; }

    public TwoSides<T> Combine<T>(T before, T mine, T theirs)
    {
        var same = EqualityComparer<T>.Default;
        if (same.Equals(mine, before) || same.Equals(mine, theirs))
        {
            return new(theirs, theirs);
        }

        if (same.Equals(theirs, before))
        {
            return new(mine, mine);
        }

        this.IsConflict = true;
        return new(mine, theirs);
    }
}
