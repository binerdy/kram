namespace Kram.Core.Models;

public sealed class ModelException : Exception
{
    public ModelException()
    {
    }

    public ModelException(string message)
        : base(message)
    {
    }

    public ModelException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public ModelException(ModelProblem problem, Exception? innerException = null)
        : base(problem.ToString(), innerException) => this.Problem = problem;

    public ModelProblem Problem { get; }
}
