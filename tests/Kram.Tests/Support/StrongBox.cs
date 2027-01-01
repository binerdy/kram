namespace Kram.Tests.Support;

internal sealed class StrongBox(int value)
{
    private int value = value;

    public bool Take(int amount) => Interlocked.Add(ref this.value, -amount) >= 0;
}
