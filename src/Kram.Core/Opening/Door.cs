using System.Security.Cryptography;
using System.Text.Json;
using Kram.Core.Foundation.Sealing;
using Kram.Core.Foundation.Storage;

namespace Kram.Core.Opening;

// The key of all notes is random and never changes. This file holds it once per way to open Kram, each time locked differently.
public sealed class Door
{
    private const string RecoveryLabel = "recovery";
    private const string PasskeyLabel = "passkey";

    private readonly string path;
    private Locks locks;

    public Door(string path)
    {
        this.path = path;
        this.locks = File.Exists(path) ? JsonSerializer.Deserialize<Locks>(File.ReadAllBytes(path), JsonSerializerOptions.Web)! : new Locks();
    }

    public bool IsNew => this.locks.Recovery is null;

    // Null as long as only the recovery code opens Kram.
    public string? Passkey => this.locks.Passkey;

    public SealingKey Create(RecoveryCode code)
    {
        if (!this.IsNew)
        {
            throw new InvalidOperationException("There are notes behind this door already.");
        }

        var key = SealingKey.Create();
        using var lockKey = code.ToKey();
        this.Save(new Locks { Recovery = lockKey.SealKey(key, RecoveryLabel) });
        return key;
    }

    public void Add(PasskeySecret secret, SealingKey key)
    {
        using var lockKey = secret.ToKey();
        this.Save(this.locks with { Passkey = secret.Passkey, Hinkelstein = lockKey.SealKey(key, PasskeyLabel) });
    }

    // One write: either the former code still opens the door or the new one does, never neither.
    public void Replace(RecoveryCode code, SealingKey key)
    {
        using var lockKey = code.ToKey();
        this.Save(this.locks with { Recovery = lockKey.SealKey(key, RecoveryLabel) });
    }

    public SealingKey Open(PasskeySecret secret) => Open(secret.ToKey(), this.locks.Hinkelstein, PasskeyLabel, OpeningProblem.PasskeyNotFound);

    public SealingKey Open(RecoveryCode code) => Open(code.ToKey(), this.locks.Recovery, RecoveryLabel, OpeningProblem.WrongRecoveryCode);

    private static SealingKey Open(SealingKey lockKey, ReadOnlyMemory<byte>? box, string label, OpeningProblem problem)
    {
        using (lockKey)
        {
            try
            {
                return lockKey.OpenKey(box.GetValueOrDefault().Span, label);
            }
            catch (CryptographicException)
            {
                throw new OpeningException(problem);
            }
        }
    }

    private void Save(Locks changed)
    {
        SafeFile.Write(this.path, JsonSerializer.SerializeToUtf8Bytes(changed, JsonSerializerOptions.Web));
        this.locks = changed;
    }

    private sealed record Locks
    {
        public ReadOnlyMemory<byte>? Recovery { get; init; }

        public string? Passkey { get; init; }

        public ReadOnlyMemory<byte>? Hinkelstein { get; init; }
    }
}
