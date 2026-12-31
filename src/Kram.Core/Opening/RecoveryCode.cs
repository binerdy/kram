using System.Security.Cryptography;
using System.Text;
using Kram.Core.Foundation.Sealing;

namespace Kram.Core.Opening;

// 260 random bits, written without letters that look alike.
public sealed class RecoveryCode
{
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const int Length = 52;
    private const int GroupLength = 4;

    private readonly string characters;

    private RecoveryCode(string characters) => this.characters = characters;

    public static RecoveryCode Create() => new(RandomNumberGenerator.GetString(Alphabet, Length));

    // Null if this cannot be a code. Spaces, dashes and small letters do not matter.
    public static RecoveryCode? Read(string text)
    {
        var characters = new string([.. text.ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).Select(Correct)]);
        return characters.Length == Length && characters.All(character => Alphabet.Contains(character, StringComparison.Ordinal)) ? new RecoveryCode(characters) : null;
    }

    public override string ToString() => string.Join('-', this.characters.Chunk(GroupLength).Select(group => new string(group)));

    internal SealingKey ToKey() => SealingKey.From(Encoding.ASCII.GetBytes(this.characters), "Kram recovery code");

    private static char Correct(char character) => character switch
    {
        'O' => '0',
        'I' or 'L' => '1',
        _ => character,
    };
}
