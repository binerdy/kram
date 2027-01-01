using Kram.Core.Foundation.Tunnels;

namespace Kram.Core.Syncing;

// A code on the screen for the camera of another device.
public interface IShownCode : IDisposable
{
    string Code { get; }

    // Until then the code works only in the same network. Afterwards it is a different one that works everywhere.
    Task OpenTunnelAsync(TunnelProgram program, HttpClient http, CancellationToken cancellation);
}
