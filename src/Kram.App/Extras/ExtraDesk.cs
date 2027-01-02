using Kram.Core.Foundation.Storage;
using Kram.Core.Foundation.Texts;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.App.Extras;

// Which extras the person uses on this device. Sealed, because it tells what somebody writes about.
public sealed class ExtraDesk
{
    private const string On = "on";
    private const string Off = "off";

    private readonly SealedFolder folder;
    private readonly Dictionary<string, bool> choices;

    // Whoever has used an extra before it could be left out keeps it.
    public ExtraDesk(IReadOnlyList<IExtra> all, SealedFolder folder, IReadOnlyCollection<Note> notes)
    {
        this.All = all;
        this.folder = folder;
        this.choices = folder.ReadAll().ToDictionary(stored => stored.Name, stored => stored.Text == On);
        foreach (var extra in all.Where(extra => !this.choices.ContainsKey(extra.Id)))
        {
            this.Set(extra, notes.Any(note => IsIn(note.Text, extra)));
        }
    }

    public event EventHandler? Changed;

    public IReadOnlyList<IExtra> All { get; }

    public IEnumerable<IExtra> Used => this.All.Where(this.IsOn);

    public bool IsOn(IExtra extra) => this.choices[extra.Id];

    public void Set(IExtra extra, bool isOn)
    {
        this.choices[extra.Id] = isOn;
        this.folder.Write(extra.Id, isOn ? On : Off);
        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    public IEnumerable<IExtra> MissingFor(string text) => this.All.Where(extra => !this.IsOn(extra) && IsIn(text, extra));

    public bool CanAsk(Flashcard card) => !this.MissingFor(card.Question).Any();

    public CardTask? Ask(Flashcard card) => this.Used.Select(extra => extra.Ask(card)).FirstOrDefault(task => task is not null);

    private static bool IsIn(string text, IExtra extra) => extra.Languages.Any(language => FencedText.Find(text, language).Any());
}
