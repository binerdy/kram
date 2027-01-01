using System.Security.Cryptography;
using System.Text;

namespace Kram.Core.Foundation.Texts;

// Two texts with the same mark are the same.
internal static class Mark
{
    public static string Of(string? text) => text is null ? string.Empty : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
