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

    public ILookup<string, GivenAnswer> ByCard => this.files.Values.SelectMany(answers => answers).OrderBy(answer => answer.Time).ToLookup(answer => answer.CardId);

    public void Add(GivenAnswer answer)
    {
        var name = $"{answer.Time.ToUniversalTime().ToString("yyyy-MM", CultureInfo.InvariantCulture)}-{this.device}";
        if (!this.files.TryGetValue(name, out var answers))
        {
            this.files[name] = answers = [];
        }

        answers.Add(answer);
        this.folder.Write(name, string.Join('\n', answers.Select(Print)));
    }

    private static string Print(GivenAnswer answer) => $"{UtcTime.Print(answer.Time)} {answer.CardId} {answer.Answer}";

    private static List<GivenAnswer> Read(string text) =>
        [.. from line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            let parts = line.Split(' ')
            select new GivenAnswer(parts[1], Enum.Parse<Answer>(parts[2]), UtcTime.Read(parts[0]))];
}
