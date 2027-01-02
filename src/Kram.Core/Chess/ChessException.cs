namespace Kram.Core.Chess;

// Place is the move or line that makes no sense, for example "12. Nxb5".
public sealed class ChessException : Exception
{
    public ChessException()
    {
    }

    public ChessException(string place)
        : base(place)
    {
    }

    public ChessException(string place, Exception innerException)
        : base(place, innerException)
    {
    }

    public string Place => this.Message;
}
