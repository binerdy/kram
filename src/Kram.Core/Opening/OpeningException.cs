namespace Kram.Core.Opening;

public sealed class OpeningException : Exception
{
    public OpeningException()
    {
    }

    public OpeningException(string message)
        : base(message)
    {
    }

    public OpeningException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public OpeningException(OpeningProblem problem, string detail = "")
        : base(detail.Length > 0 ? detail : problem.ToString()) => this.Problem = problem;

    public OpeningProblem Problem { get; } = OpeningProblem.Failed;
}
