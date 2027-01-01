using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Kram.Core.Opening;

// The connection that hink and the browser use as well: a length, then JSON, in both directions.
public sealed class HinkelsteinPipe(string name = HinkelsteinPipe.DefaultName) : IWayToHinkelstein
{
    public const string DefaultName = "hinkelstein-shell";

    private const string Purpose = "Kram";
    private const int ConnectTimeout = 2000;
    private const int LongestAnswer = 1024 * 1024;

    public async Task<string> AskAsync(bool isNew, string options, CancellationToken cancellation)
    {
        var request = new JsonObject
        {
            ["$type"] = "passkey",
            ["purpose"] = Purpose,
            ["page"] = $"https://{Hinkelstein.Site}",
            ["isNew"] = isNew,
            ["options"] = options,
        };
        var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await using (pipe.ConfigureAwait(false))
        {
            try
            {
                await pipe.ConnectAsync(ConnectTimeout, cancellation).ConfigureAwait(false);
                await WriteAsync(pipe, JsonSerializer.SerializeToUtf8Bytes(request), cancellation).ConfigureAwait(false);
                return Read(await ReadAsync(pipe, cancellation).ConfigureAwait(false));
            }
            catch (TimeoutException)
            {
                throw new OpeningException(OpeningProblem.HinkelsteinIsNotRunning);
            }
            catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
            {
                throw new OpeningException(OpeningProblem.Failed, exception.Message);
            }
        }
    }

    private static string Read(byte[] reply)
    {
        var answer = JsonSerializer.Deserialize<Answer>(reply, JsonSerializerOptions.Web)!;
        return answer switch
        {
            { Problem: "None", Values: [var value, ..] } => value,
            { Problem: "Refused" } => throw new OpeningException(OpeningProblem.Refused),
            { Problem: "NotFound" } => throw new OpeningException(OpeningProblem.PasskeyNotFound),
            { Problem: "NoVault" } => throw new OpeningException(OpeningProblem.HinkelsteinHasNoVault),
            _ => throw new OpeningException(OpeningProblem.Failed, $"{answer.Problem} {answer.Detail}".Trim()),
        };
    }

    private static async Task WriteAsync(Stream pipe, byte[] message, CancellationToken cancellation)
    {
        var size = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(size, message.Length);
        await pipe.WriteAsync(size, cancellation).ConfigureAwait(false);
        await pipe.WriteAsync(message, cancellation).ConfigureAwait(false);
        await pipe.FlushAsync(cancellation).ConfigureAwait(false);
    }

    private static async Task<byte[]> ReadAsync(Stream pipe, CancellationToken cancellation)
    {
        var size = new byte[sizeof(int)];
        await pipe.ReadExactlyAsync(size, cancellation).ConfigureAwait(false);
        var length = BinaryPrimitives.ReadInt32LittleEndian(size);
        if (length is < 0 or > LongestAnswer)
        {
            throw new IOException("The answer is too long.");
        }

        var message = new byte[length];
        await pipe.ReadExactlyAsync(message, cancellation).ConfigureAwait(false);
        return message;
    }

    private sealed record Answer(string Problem, IReadOnlyList<string>? Values, string? Detail);
}
