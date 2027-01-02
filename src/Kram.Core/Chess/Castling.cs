namespace Kram.Core.Chess;

[Flags]
public enum Castling
{
    None = 0,
    WhiteShort = 1,
    WhiteLong = 2,
    BlackShort = 4,
    BlackLong = 8,
}
