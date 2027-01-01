using System.Security.Cryptography;
using System.Text;
using Kram.Core.Foundation.Sealing;
using Kram.Core.Foundation.Texts;

namespace Kram.Core.Foundation.Storage;

// Keeps texts under a name. On the disk both are encrypted, because a name alone can tell a lot.
// Shared with other devices, it also remembers what was deleted: a lost file must not delete the same text on another device.
public sealed class SealedFolder(string path, SealingKey key, bool isShared = false)
{
    private const string Ending = ".kram";
    private const string DeletedEnding = ".gone";
    private const char NameEnd = '\n';
    private const char MarkEnd = '\n';

    private readonly Dictionary<string, IReadOnlySet<string>> deleted = [];

    // Files that could not be opened. They stay where they are.
    public int Damaged { get; private set; }

    // The marks of the texts that were deleted under each name. They stay for good: a device that was away for long may still have such a text.
    public IReadOnlyDictionary<string, IReadOnlySet<string>> Deleted => this.deleted;

    public IReadOnlyList<StoredText> ReadAll()
    {
        this.Damaged = 0;
        this.deleted.Clear();
        var texts = this.Read(Ending);

        // If Kram stopped halfway through deleting, the text counts.
        foreach (var gone in this.Read(DeletedEnding).ExceptBy(texts.Select(text => text.Name), gone => gone.Name))
        {
            this.deleted[gone.Name] = gone.Text.Split(MarkEnd, StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        }

        return texts;
    }

    public void Write(string name, string text)
    {
        this.Write(name, text, Ending);
        if (this.deleted.Remove(name))
        {
            SafeFile.Delete(this.PathOf(key.Disguise(name), DeletedEnding));
        }
    }

    public void Delete(string name)
    {
        var file = this.PathOf(key.Disguise(name), Ending);
        if (isShared && File.Exists(file))
        {
            this.NoteDeletion(name, this.TryRead(file) is { } last ? [Mark.Of(last.Text)] : []);
        }

        SafeFile.Delete(file);
    }

    public void NoteDeletion(string name, IEnumerable<string> marks)
    {
        var all = this.deleted.GetValueOrDefault(name, new HashSet<string>()).Union(marks).ToHashSet();
        this.Write(name, string.Join(MarkEnd, all.Order(StringComparer.Ordinal)), DeletedEnding);
        this.deleted[name] = all;
    }

    private List<StoredText> Read(string ending)
    {
        var texts = new List<StoredText>();
        foreach (var file in Directory.Exists(path) ? Directory.EnumerateFiles(path, $"*{ending}") : [])
        {
            if (this.TryRead(file) is { } text)
            {
                texts.Add(text);
            }
            else
            {
                this.Damaged++;
            }
        }

        return texts;
    }

    private StoredText? TryRead(string file)
    {
        try
        {
            var content = Encoding.UTF8.GetString(key.Open(File.ReadAllBytes(file), Path.GetFileNameWithoutExtension(file)));
            var end = content.IndexOf(NameEnd, StringComparison.Ordinal);
            return new StoredText(content[..end], content[(end + 1)..]);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private void Write(string name, string text, string ending)
    {
        var disguise = key.Disguise(name);
        SafeFile.Write(this.PathOf(disguise, ending), key.Seal(Encoding.UTF8.GetBytes($"{name}{NameEnd}{text}"), disguise));
    }

    private string PathOf(string disguise, string ending) => Path.Combine(path, disguise + ending);
}
