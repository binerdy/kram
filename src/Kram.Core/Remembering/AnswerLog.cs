using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Kram.Core.Foundation.Storage;
using Kram.Core.Foundation.Texts;

namespace Kram.Core.Remembering;

// Every device writes its own file per month, so two devices never change the same one.
public sealed class AnswerLog
{
    private readonly SealedFolder folder;
    private readonly string device;
    private readonly Dictionary<string, List<GivenAnswer>> files;

    public AnswerLog(SealedFolder folder, string device)
    {
        this.folder = folder;
        this.device = device;
        this.files = folder.ReadAll().ToDictionary(stored => stored.Name, stored => Read(stored.Text));
    }

    public event EventHandler? Changed;

    // One text per month and device.
    public IReadOnlyDictionary<string, string> Texts => this.files.ToDictionary(file => file.Key, file => Print(file.Value));

    // Sorting years of answers takes a while, so it happens only after a change.
    [AllowNull]
    public ILookup<string, GivenAnswer> ByCard
    {
        get => field ??= this.files.Values.SelectMany(answers => answers).OrderBy(answer => answer.Time).ToLookup(answer => answer.CardId);
        private set;
    }

    public void Add(GivenAnswer answer)
    {
        var name = $"{answer.Time.ToUniversalTime().ToString("yyyy-MM", CultureInfo.InvariantCulture)}-{this.device}";
        if (!this.files.TryGetValue(name, out var answers))
        {
            this.files[name] = answers = [];
        }

        answers.Add(answer);
        this.ByCard = null;
        this.folder.Write(name, Print(answers));
        this.Announce();
    }

    // From another device. Whoever takes over many at once announces them at the end.
    public void TakeOver(string name, string text)
    {
        this.files[name] = Read(text);
        this.ByCard = null;
        this.folder.Write(name, text);
    }

    public void Announce() => this.Changed?.Invoke(this, EventArgs.Empty);

    private static string Print(List<GivenAnswer> answers) => string.Join('\n', answers.Select(Print));

    private static string Print(GivenAnswer answer) => $"{UtcTime.Print(answer.Time)} {answer.CardId} {answer.Answer}";

    private static List<GivenAnswer> Read(string text) =>
        [.. from line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            let parts = line.Split(' ')
            select new GivenAnswer(parts[1], Enum.Parse<Answer>(parts[2]), UtcTime.Read(parts[0]))];
}
