using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Kram.App.Devices;

// Cloudflare does not tell how far it is, so this goes by how long it usually takes and slows down instead of claiming to be finished.
public sealed partial class OpeningEstimate : ObservableObject
{
    private const int MostBeforeItIsOpen = 95;

    private static readonly TimeSpan Usual = TimeSpan.FromSeconds(45);

    private readonly TimeProvider time;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(0.5) };
    private long start;

    public OpeningEstimate(TimeProvider time)
    {
        this.time = time;
        this.timer.Tick += (_, _) => this.Percent = PercentAfter(this.time.GetElapsedTime(this.start));
    }

    [ObservableProperty]
    public partial int Percent { get; private set; }

    public static int PercentAfter(TimeSpan waited) => (int)(MostBeforeItIsOpen * (1 - Math.Exp(-waited / Usual)));

    public void Start()
    {
        this.start = this.time.GetTimestamp();
        this.Percent = 0;
        this.timer.Start();
    }

    public void Stop() => this.timer.Stop();
}
