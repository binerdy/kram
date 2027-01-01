using System.Text.Json;

namespace Kram.Core.Foundation.Tunnels;

// A new tunnel gets a new name, which the world learns a few seconds later, on bad days at Cloudflare only after minutes.
internal static class TunnelName
{
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(4);

    // Whoever asks too early is told for a minute that the name does not exist, so the other device must not see it before.
    public static async Task WaitUntilKnownAsync(string host, HttpClient http, TimeProvider time, CancellationToken cancellation)
    {
        var start = time.GetTimestamp();
        do
        {
            await Task.Delay(Pause, time, cancellation).ConfigureAwait(false);
            if (await IsKnownAsync(host, http, cancellation).ConfigureAwait(false))
            {
                return;
            }
        }
        while (time.GetElapsedTime(start) < Patience);
        throw new TimeoutException("The tunnel got no address.");
    }

    private static async Task<bool> IsKnownAsync(string host, HttpClient http, CancellationToken cancellation)
    {
        using var question = new HttpRequestMessage(HttpMethod.Get, new Uri($"https://cloudflare-dns.com/dns-query?name={host}&type=A", UriKind.Absolute));
        question.Headers.Accept.ParseAdd("application/dns-json");
        using var response = await http.SendAsync(question, cancellation).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var text = await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false);
        using var answer = JsonDocument.Parse(text);
        return answer.RootElement.TryGetProperty("Answer", out var addresses) && addresses.GetArrayLength() > 0;
    }
}
