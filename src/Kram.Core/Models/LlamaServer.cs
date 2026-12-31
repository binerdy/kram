using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace Kram.Core.Models;

// One running llama-server. Only this computer can reach it, and only with the key.
internal sealed class LlamaServer : IModelServer
{
    private const int KeySize = 24;

    private static readonly TimeSpan LongestStart = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan LongestAnswer = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromMilliseconds(200);

    private readonly Process process;

    private LlamaServer(Process process, int port, string key)
    {
        this.process = process;
        this.Http = new HttpClient(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false })
        {
            BaseAddress = new UriBuilder(Uri.UriSchemeHttp, IPAddress.Loopback.ToString(), port).Uri,
            Timeout = LongestAnswer,
        };
        this.Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
    }

    public HttpClient Http { get; }

    public bool IsRunning => !this.process.HasExited;

    public static async Task<LlamaServer> StartAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellation)
    {
        var port = FindFreePort();
        var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(KeySize));
        string[] all = [.. arguments, "--host", IPAddress.Loopback.ToString(), "--port", port.ToString(CultureInfo.InvariantCulture)];
        var start = new ProcessStartInfo(program, all) { CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
        if (OperatingSystem.IsWindows())
        {
            start.KillOnParentExit = true;
        }

        start.Environment["LLAMA_API_KEY"] = key;
        try
        {
            var process = Process.Start(start)!;

            // Unread output would stop the program as soon as its buffer is full.
            process.BeginErrorReadLine();
            process.BeginOutputReadLine();
            var server = new LlamaServer(process, port, key);
            try
            {
                await server.WaitUntilReadyAsync(cancellation).ConfigureAwait(false);
                return server;
            }
            catch
            {
                server.Dispose();
                throw;
            }
        }
        catch (Win32Exception exception)
        {
            throw new ModelException(ModelProblem.DidNotStart, exception);
        }
    }

    public void Dispose()
    {
        try
        {
            this.process.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            // It has already ended.
        }

        this.process.Dispose();
        this.Http.Dispose();
    }

    private static int FindFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private async Task WaitUntilReadyAsync(CancellationToken cancellation)
    {
        var began = Stopwatch.GetTimestamp();
        while (this.IsRunning && Stopwatch.GetElapsedTime(began) < LongestStart)
        {
            if (await this.IsReadyAsync(cancellation).ConfigureAwait(false))
            {
                return;
            }

            await Task.Delay(BetweenLooks, cancellation).ConfigureAwait(false);
        }

        throw new ModelException(ModelProblem.DidNotStart);
    }

    private async Task<bool> IsReadyAsync(CancellationToken cancellation)
    {
        try
        {
            using var response = await this.Http.GetAsync(new Uri("health", UriKind.Relative), cancellation).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }
}
