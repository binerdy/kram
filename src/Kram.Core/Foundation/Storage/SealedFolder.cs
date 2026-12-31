using System.Security.Cryptography;
using System.Text;
using Kram.Core.Foundation.Sealing;

namespace Kram.Core.Foundation.Storage;

// Keeps texts under a name. On the disk both are encrypted, because a name alone can tell a lot.
public sealed class SealedFolder(string path, SealingKey key)
{
    private const string Ending = ".kram";
    private const char NameEnd = '\n';

    // Files that could not be opened. They stay where they are.
    public int Damaged { get; private set; }

    public IReadOnlyList<StoredText> ReadAll()
    {
        this.Damaged = 0;
        var texts = new List<StoredText>();
        foreach (var file in Directory.Exists(path) ? Directory.EnumerateFiles(path, $"*{Ending}") : [])
        {
            try
            {
                var content = Encoding.UTF8.GetString(key.Open(File.ReadAllBytes(file), Path.GetFileNameWithoutExtension(file)));
                var end = content.IndexOf(NameEnd, StringComparison.Ordinal);
                texts.Add(new StoredText(content[..end], content[(end + 1)..]));
            }
            catch (CryptographicException)
            {
                this.Damaged++;
            }
        }

        return texts;
    }

    public void Write(string name, string text)
    {
        var disguise = key.Disguise(name);
        SafeFile.Write(this.PathOf(disguise), key.Seal(Encoding.UTF8.GetBytes($"{name}{NameEnd}{text}"), disguise));
    }

    public void Delete(string name)
    {
        var file = this.PathOf(key.Disguise(name));
        if (File.Exists(file))
        {
            File.Delete(file);
        }
    }

    private string PathOf(string disguise) => Path.Combine(path, disguise + Ending);
}
