using System.Text.Json;
using Kram.Core.Foundation.Storage;

namespace Kram.Core.Remembering;

// The only thing about the notes that lies on the disk unencrypted: how many cards fall due on which day.
// The reminder needs it while Kram is closed. For the day it was written the number is exact, for later days it is a guess.
public sealed record WaitingCards(DateOnly Written, int OnThatDay, int DailyLimit, int NeverSeen, IReadOnlyDictionary<DateOnly, int> Due)
{
    public static WaitingCards Read(string path) => File.Exists(path)
        ? JsonSerializer.Deserialize<WaitingCards>(File.ReadAllBytes(path), JsonSerializerOptions.Web)!
        : new WaitingCards(default, 0, 0, 0, new Dictionary<DateOnly, int>());

    public int CountOn(DateOnly day)
    {
        if (day == this.Written)
        {
            return this.OnThatDay;
        }

        var due = this.Due.Where(due => due.Key <= day).Sum(due => due.Value);
        return Math.Min(this.DailyLimit, due + Math.Min(this.NeverSeen, StudyPlan.NewPerDay(this.DailyLimit)));
    }

    public void Write(string path) => SafeFile.Write(path, JsonSerializer.SerializeToUtf8Bytes(this, JsonSerializerOptions.Web));
}
