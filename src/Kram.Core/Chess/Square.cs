namespace Kram.Core.Chess;

// Counted from zero, so a1 is (0, 0).
public readonly record struct Square(int File, int Rank)
{
    public const int PerSide = 8;

    public static IReadOnlyList<Square> All { get; } = [.. Enumerable.Range(0, PerSide * PerSide).Select(index => new Square(index % PerSide, index / PerSide))];

    public bool IsOnBoard => this.File is >= 0 and < PerSide && this.Rank is >= 0 and < PerSide;

    public bool IsLight => (this.File + this.Rank) % 2 == 1;

    public string Name => $"{(char)('a' + this.File)}{this.Rank + 1}";

    internal int Index => (this.Rank * PerSide) + this.File;

    public static Square Read(string name) => new(name[0] - 'a', name[1] - '1');

    public Square Step(int files, int ranks) => new(this.File + files, this.Rank + ranks);
}
