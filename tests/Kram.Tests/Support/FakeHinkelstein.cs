using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text;
using System.Text.Json.Nodes;

namespace Kram.Tests.Support;

internal static class FakeHinkelstein
{
    public const string Secret = """{"problem":"None","values":["{\"id\":\"cGFzcw\",\"clientExtensionResults\":{\"prf\":{\"results\":{\"first\":\"c2VjcmV0\"}}}}"],"detail":""}""";
    public const string OtherSecret = """{"problem":"None","values":["{\"id\":\"cGFzcw\",\"clientExtensionResults\":{\"prf\":{\"results\":{\"first\":\"b3RoZXI\"}}}}"],"detail":""}""";
    public const string Refusal = """{"problem":"Refused","values":[],"detail":""}""";

    public static async Task<JsonNode> AnswerOnceAsync(string name, string reply)
    {
        await using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.WaitForConnectionAsync();
        var size = new byte[sizeof(int)];
        await pipe.ReadExactlyAsync(size);
        var request = new byte[BinaryPrimitives.ReadInt32LittleEndian(size)];
        await pipe.ReadExactlyAsync(request);
        var answer = Encoding.UTF8.GetBytes(reply);
        BinaryPrimitives.WriteInt32LittleEndian(size, answer.Length);
        await pipe.WriteAsync(size);
        await pipe.WriteAsync(answer);
        return JsonNode.Parse(request)!;
    }
}
