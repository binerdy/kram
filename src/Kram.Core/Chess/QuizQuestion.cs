namespace Kram.Core.Chess;

public sealed record QuizQuestion(GamePoint At, GamePoint Wanted, IReadOnlyList<GamePoint> AlsoGood);
