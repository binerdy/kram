using System.Buffers.Binary;
using System.Text;

namespace Kram.Core.Foundation.Ssh;

internal sealed class SshReader(ReadOnlyMemory<byte> content)
{
    private ReadOnlyMemory<byte> rest = content;

    public bool IsAtEnd => this.rest.IsEmpty;

    public byte Byte() => this.Take(1).Span[0];

    public uint Number() => BinaryPrimitives.ReadUInt32BigEndian(this.Take(sizeof(uint)).Span);

    public ReadOnlyMemory<byte> Bytes() => this.Take(checked((int)this.Number()));

    public string Text() => Encoding.UTF8.GetString(this.Bytes().Span);

    public ReadOnlyMemory<byte> Take(int length)
    {
        if (length > this.rest.Length)
        {
            throw new InvalidDataException("The SSH message is incomplete.");
        }

        var taken = this.rest[..length];
        this.rest = this.rest[length..];
        return taken;
    }
}
