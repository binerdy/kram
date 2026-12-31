using System.IO.Compression;

namespace Kram.Core.Models;

// The program and the models on the disk. A file only gets its final name after it was checked.
public sealed class ModelFolder(string path, HttpClient http, ModelCatalog catalog, params IReadOnlyList<string> otherFolders)
{
    private const long Reserve = 1_000_000_000;

    public ModelCatalog Catalog => catalog;

    public string Program => Path.Combine(this.ProgramFolder, "llama-server.exe");

    public LocalModel? Writer => File.Exists(this.Program) ? catalog.Writers.FirstOrDefault(this.Has) : null;

    public LocalModel? Comparer => File.Exists(this.Program) && this.Has(catalog.Comparer) ? catalog.Comparer : null;

    private string ProgramFolder => Path.Combine(path, $"llama.cpp-{catalog.ProgramVersion}");

    public string PathOf(LocalModel model) => Path.Combine(path, model.File.Name);

    public long ToDownload(LocalModel writer) => this.Missing(writer).Where(file => this.FindElsewhere(file) is null).Sum(file => file.Size);

    public async Task LoadAsync(LocalModel writer, Action<double> progress, CancellationToken cancellation)
    {
        Directory.CreateDirectory(path);
        if (new DriveInfo(Path.GetFullPath(path)).AvailableFreeSpace < this.ToDownload(writer) + Reserve)
        {
            throw new ModelException(ModelProblem.NotEnoughSpace);
        }

        var missing = this.Missing(writer).ToList();
        var total = (double)missing.Sum(file => file.Size);
        var done = 0L;
        foreach (var file in missing)
        {
            var target = Path.Combine(path, file.Name);
            if (!await this.TakeFromElsewhereAsync(file, target, cancellation).ConfigureAwait(false))
            {
                await Download.LoadAsync(http, file, target, loaded => progress((done + loaded) / total), cancellation).ConfigureAwait(false);
            }

            if (file == catalog.Program)
            {
                await this.UnpackAsync(target, cancellation).ConfigureAwait(false);
            }

            done += file.Size;
            progress(done / total);
        }
    }

    public void KeepOnly(LocalModel? writer)
    {
        foreach (var other in catalog.Writers.Where(other => other != writer))
        {
            File.Delete(this.PathOf(other));
            File.Delete($"{this.PathOf(other)}.part");
        }

        foreach (var old in Directory.GetDirectories(path, "llama.cpp-*").Where(old => old != this.ProgramFolder || writer is null))
        {
            Directory.Delete(old, recursive: true);
        }

        if (writer is null)
        {
            File.Delete(this.PathOf(catalog.Comparer));
            File.Delete($"{this.PathOf(catalog.Comparer)}.part");
        }
    }

    private bool Has(LocalModel model) => Download.LengthOf(this.PathOf(model)) == model.File.Size;

    private IEnumerable<CheckedFile> Missing(LocalModel writer)
    {
        if (!File.Exists(this.Program))
        {
            yield return catalog.Program;
        }

        foreach (var model in new[] { catalog.Comparer, writer }.Where(model => !this.Has(model)))
        {
            yield return model.File;
        }
    }

    // Waygate keeps the file under its name, Ollama under its fingerprint.
    private string? FindElsewhere(CheckedFile file) => otherFolders
        .SelectMany(folder => new[] { Path.Combine(folder, file.Name), Path.Combine(folder, $"sha256-{file.Sha256}") })
        .FirstOrDefault(other => Download.LengthOf(other) == file.Size);

    // A hard link takes no space, and the file stays when the other app deletes its own.
    private async Task<bool> TakeFromElsewhereAsync(CheckedFile file, string target, CancellationToken cancellation)
    {
        try
        {
            if (this.FindElsewhere(file) is { } other && await Download.IsGenuineAsync(file, other, cancellation).ConfigureAwait(false))
            {
                File.CreateHardLink(target, other);
                return true;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Another drive or a locked file. Then it is downloaded.
        }

        return false;
    }

    private async Task UnpackAsync(string archive, CancellationToken cancellation)
    {
        var unfinished = $"{this.ProgramFolder}.new";
        if (Directory.Exists(unfinished))
        {
            Directory.Delete(unfinished, recursive: true);
        }

        await ZipFile.ExtractToDirectoryAsync(archive, unfinished, cancellation).ConfigureAwait(false);
        if (Directory.Exists(this.ProgramFolder))
        {
            Directory.Delete(this.ProgramFolder, recursive: true);
        }

        Directory.Move(unfinished, this.ProgramFolder);
        File.Delete(archive);
    }
}
