using System.Security.Cryptography;
using System.Text;
using Kram.Core.Chess;
using Kram.Core.Foundation.Texts;

namespace Kram.Core.Remembering;

// A flashcard whose question is a position on the board. The first line of its answer holds the moves that count as right.
public sealed record ChessCard(Position Position, IReadOnlyList<Move> Good)
{
    private const string Language = "fen";
    private const string Or = " / ";
    private const int IdBytes = 8;

    // The same on every device and in every game, so all tries at one position count together.
    public static string IdOf(Position position) => $"position-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Fen.PrintWithoutHistory(position))).AsSpan(0, IdBytes))}";

    public static ChessCard? Read(Flashcard card)
    {
        if (FencedText.Find(card.Question, Language).FirstOrDefault() is not { } fen)
        {
            return null;
        }

        try
        {
            var position = Fen.Read(fen);
            var good = card.Solution.Split('\n')[0].Split(Or).Select(label => MoveText.Read(position, label.Split(' ')[^1].TrimEnd('!', '?'))).OfType<Move>().ToList();
            return good.Count > 0 ? new ChessCard(position, good) : null;
        }
        catch (ChessException)
        {
            return null;
        }
    }

    public static CardDraft Draft(string question, QuizQuestion asked)
    {
        var moves = string.Join(Or, asked.AlsoGood.Prepend(asked.Wanted).Select(move => move.Label));
        return new CardDraft($"{question}\n\n{FencedText.Print(Language, Fen.Print(asked.At.Position))}", $"{moves}\n\n{asked.Wanted.Comment}".Trim());
    }

    public static string WithoutPosition(string question) => FencedText.Without(question, Language);
}
