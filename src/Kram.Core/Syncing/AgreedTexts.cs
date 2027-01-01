using System.Globalization;
using Kram.Core.Foundation.Storage;

namespace Kram.Core.Syncing;

// What this device and one other had in common last. Only with it can Kram tell who changed something.
internal sealed class AgreedTexts
{
    private readonly SealedFolder folder;
    private readonly Dictionary<ItemKey, AgreedText> texts;

    public AgreedTexts(SealedFolder folder)
    {
        this.folder = folder;
        this.texts = folder.ReadAll().ToDictionary(stored => ReadKey(stored.Name), stored => ReadText(stored.Text));
    }

    public IReadOnlyCollection<ItemKey> Keys => this.texts.Keys;

    public AgreedText? Find(ItemKey key) => this.texts.GetValueOrDefault(key);

    public void Note(Agreement agreement, int round)
    {
        if (agreement.Text is not { } text)
        {
            this.folder.Delete(NameOf(agreement.Key));
            this.texts.Remove(agreement.Key);
        }
        else if (this.Find(agreement.Key)?.Text != text)
        {
            this.folder.Write(NameOf(agreement.Key), string.Create(CultureInfo.InvariantCulture, $"{round}\n{text}"));
            this.texts[agreement.Key] = new AgreedText(round, text);
        }
    }

    private static string NameOf(ItemKey key) => $"{key.Kind}/{key.Name}";

    private static ItemKey ReadKey(string name)
    {
        var parts = name.Split('/', 2);
        return new ItemKey(parts[0], parts[1]);
    }

    private static AgreedText ReadText(string stored)
    {
        var parts = stored.Split('\n', 2);
        return new AgreedText(int.Parse(parts[0], CultureInfo.InvariantCulture), parts[1]);
    }
}
