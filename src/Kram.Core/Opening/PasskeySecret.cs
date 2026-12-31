using Kram.Core.Foundation.Sealing;

namespace Kram.Core.Opening;

// What Hinkelstein hands over after the touch of the YubiKey: the same secret every time.
public sealed record PasskeySecret(string Passkey, ReadOnlyMemory<byte> Secret)
{
    internal SealingKey ToKey() => SealingKey.From(this.Secret.Span, "Kram passkey");
}
