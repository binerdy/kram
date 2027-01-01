using System.Security.Cryptography;
using System.Text;
using Kram.Core.Foundation.Storage;
using Kram.Core.Foundation.Texts;

namespace Kram.Core.Notes;

// Waits for the person to decide. Until then, the note itself stays readable as it is.
public sealed class OtherVersions
{
    private const int MarkLength = 8;

    private readonly SealedFolder folder;
    private readonly Dictionary<string, OtherVersion> versions;

    public OtherVersions(SealedFolder folder)
    {
        this.folder = folder;
        this.versions = folder.ReadAll().ToDictionary(stored => stored.Name, stored => Read(stored.Name, stored.Text));
    }

    public event EventHandler? Changed;

    public IReadOnlyCollection<OtherVersion> All => this.versions.Values;

    public IReadOnlyDictionary<string, IReadOnlySet<string>> Deleted => this.folder.Deleted;

    // The id follows from the content, so the same version never waits twice.
    public static OtherVersion Create(string noteId, string device, Note? note)
    {
        var version = new OtherVersion(string.Empty, noteId, device, note);
        var mark = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Print(version))))[..MarkLength];
        return version with { Id = $"{noteId}-{mark}" };
    }

    public static string Print(OtherVersion version) => new HeadedText(
        new Dictionary<string, string> { ["version of"] = version.NoteId, ["written on"] = version.Device },
        version.Note is { } note ? NoteMarkdown.Print(note) : string.Empty).Print();

    public static OtherVersion Read(string id, string text)
    {
        var headed = HeadedText.Read(text);
        var noteId = headed.Get("version of");
        return new OtherVersion(id, noteId, headed.Get("written on"), headed.Text.Length > 0 ? NoteMarkdown.Read(noteId, headed.Text) : null);
    }

    public IReadOnlyList<OtherVersion> Of(string noteId) => [.. this.versions.Values.Where(version => version.NoteId == noteId).OrderBy(version => version.Id, StringComparer.Ordinal)];

    public void Delete(string id)
    {
        this.TakeOverDeletion(id);
        this.Announce();
    }

    public void DeleteOf(string noteId)
    {
        foreach (var version in this.Of(noteId))
        {
            this.Delete(version.Id);
        }
    }

    public void Move(string fromNote, string toNote)
    {
        foreach (var version in this.Of(fromNote))
        {
            this.TakeOver(Create(toNote, version.Device, version.Note is { } note ? note with { Id = toNote } : null));
            this.TakeOverDeletion(version.Id);
        }

        this.Announce();
    }

    // Whoever takes over many at once announces them at the end.
    public void TakeOver(OtherVersion version)
    {
        this.folder.Write(version.Id, Print(version));
        this.versions[version.Id] = version;
    }

    public void TakeOverDeletion(string id)
    {
        this.folder.Delete(id);
        this.versions.Remove(id);
    }

    public void NoteDeletion(string id, IEnumerable<string> marks) => this.folder.NoteDeletion(id, marks);

    public void Announce() => this.Changed?.Invoke(this, EventArgs.Empty);
}
