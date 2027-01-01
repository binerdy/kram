namespace Kram.Core.Syncing;

public sealed class SyncException : Exception
{
    public SyncException()
    {
    }

    public SyncException(string message)
        : base(message)
    {
    }

    public SyncException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public SyncException(SyncProblem problem, Exception? innerException = null)
        : base(problem.ToString(), innerException) => this.Problem = problem;

    public SyncProblem Problem { get; }
}
