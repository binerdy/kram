using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Kram.Core.Foundation.Tunnels;

// Runs cloudflared, which gives one port of this computer a public address for as long as it runs.
public sealed partial class QuickTunnel : IDisposable
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(40);

    private readonly Process process;

    private QuickTunnel(Process process, string host)
    {
        this.process = process;
        this.Host = host;
    }

    public string Host { get; }

    public static bool IsHost(string name) => HostName().IsMatch(name);

    public static async Task<QuickTunnel> OpenAsync(string program, int port, CancellationToken cancellation)
    {
        StopLeftovers(program);

        // A configuration of the user's own Cloudflare tunnels would keep a quick one from starting.
        var settings = Path.Combine(Path.GetDirectoryName(program)!, "cloudflared.yml");
        await File.WriteAllTextAsync(settings, "{}", cancellation).ConfigureAwait(false);
        var start = new ProcessStartInfo(program) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in new[] { "tunnel", "--config", settings, "--no-autoupdate", "--url", string.Create(CultureInfo.InvariantCulture, $"http://127.0.0.1:{port}") })
        {
            start.ArgumentList.Add(argument);
        }

        var process = new Process { StartInfo = start, EnableRaisingEvents = true };
        try
        {
            return new QuickTunnel(process, await StartAsync(process, cancellation).ConfigureAwait(false));
        }
        catch
        {
            Stop(process);
            throw;
        }
    }

    public void Dispose() => Stop(this.process);

    // The address is announced first, but it works only once a connection to Cloudflare is registered.
    private static async Task<string> StartAsync(Process process, CancellationToken cancellation)
    {
        var host = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Read(string? line)
        {
            if (Address().Match(line ?? string.Empty) is { Success: true } address)
            {
                host.TrySetResult(address.Groups[1].Value);
            }

            if (line?.Contains("Registered tunnel connection", StringComparison.Ordinal) == true)
            {
                connected.TrySetResult();
            }
        }

        process.ErrorDataReceived += (_, output) => Read(output.Data);
        process.OutputDataReceived += (_, output) => Read(output.Data);
        process.Exited += (_, _) =>
        {
            var problem = new IOException("The tunnel program stopped before it was ready.");
            host.TrySetException(problem);
            connected.TrySetException(problem);
        };
        process.Start();
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();
        await Task.WhenAll(host.Task, connected.Task).WaitAsync(StartTimeout, cancellation).ConfigureAwait(false);
        return await host.Task.ConfigureAwait(false);
    }

    // After a crash of Kram its tunnel would stay open.
    private static void StopLeftovers(string program)
    {
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(program)))
        {
            try
            {
                if (process.MainModule?.FileName.Equals(program, StringComparison.OrdinalIgnoreCase) == true)
                {
                    process.Kill();
                }
            }
            catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                // It belongs to somebody else or has ended meanwhile.
            }
            finally
            {
                process.Dispose();
            }
        }
    }

    private static void Stop(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // It has ended already or never started.
        }

        process.Dispose();
    }

    // Error lines mention api.trycloudflare.com, which is not a tunnel.
    [GeneratedRegex(@"https://(?!api\.)([a-z0-9\-]+\.trycloudflare\.com)")]
    private static partial Regex Address();

    [GeneratedRegex(@"^(?!api\.)[a-z0-9\-]+\.trycloudflare\.com\z", RegexOptions.IgnoreCase)]
    private static partial Regex HostName();
}
