using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace Kram.Core.Foundation.Ssh;

// The data types of the SSH protocol (RFC 4251, section 5).
internal sealed class SshWriter
{
    private readonly ArrayBufferWriter<byte> content = new();

    public SshWriter Number(uint value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        this.content.Write(bytes);
        return this;
    }

    public SshWriter Byte(byte value)
    {
        this.content.Write([value]);
        return this;
    }

    public SshWriter Text(string value) => this.Bytes(Encoding.UTF8.GetBytes(value));

    public SshWriter Bytes(ReadOnlySpan<byte> value)
    {
        this.Number((uint)value.Length);
        this.content.Write(value);
        return this;
    }

    // A leading zero keeps the number from being read as negative.
    public SshWriter Whole(ReadOnlySpan<byte> number)
    {
        var digits = number.TrimStart((byte)0);
        return digits.Length > 0 && digits[0] >= 0x80 ? this.Bytes([0, .. digits]) : this.Bytes(digits);
    }

    public byte[] ToArray() => this.content.WrittenSpan.ToArray();
}
