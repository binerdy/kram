namespace Kram.Core.Remembering;

public sealed record GivenAnswer(string CardId, Answer Answer, DateTimeOffset Time);
