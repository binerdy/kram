namespace Kram.Tests.Support;

// Chance that comes out the same every time, so that a failed test can be repeated.
internal sealed class Dice(uint seed)
{
    private ulong state = seed + 1UL;

    public int Roll(int sides)
    {
        this.state = (this.state * 6364136223846793005UL) + 1442695040888963407UL;
        return (int)((this.state >> 33) % (ulong)sides);
    }

    public T Pick<T>(IReadOnlyList<T> choices) => choices[this.Roll(choices.Count)];
}
