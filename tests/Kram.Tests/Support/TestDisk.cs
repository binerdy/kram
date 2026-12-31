using Kram.Core.Foundation.Sealing;
using Kram.Core.Foundation.Storage;
using Kram.Core.Notes;
using Kram.Core.Remembering;

namespace Kram.Tests.Support;

internal sealed class TestDisk : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("kram").FullName;

    public SealingKey Key { get; } = SealingKey.Create();

    public TestClock Clock { get; } = new();

    public SealedFolder Folder(string name) => new(System.IO.Path.Combine(this.Path, name), this.Key.For(name));

    public Notebook OpenNotebook() => new(this.Folder("notes"), this.Clock);

    public CardBox OpenCards() => new(this.Folder("cards"), this.Clock);

    public AnswerLog OpenAnswers(string device = "desk") => new(this.Folder("answers"), device);

    public void Dispose()
    {
        this.Key.Dispose();
        Directory.Delete(this.Path, recursive: true);
    }
}
