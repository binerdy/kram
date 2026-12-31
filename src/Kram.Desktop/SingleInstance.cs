namespace Kram.Desktop;

// Two running copies would write the same notes. A second start brings the first one to the front instead.
internal sealed class SingleInstance : IDisposable
{
    private readonly FileStream claim;
    private readonly FileSystemWatcher watcher;

    private SingleInstance(FileStream claim)
    {
        this.claim = claim;
        this.watcher = new FileSystemWatcher(DesktopFolders.Data, Path.GetFileName(KnockPath)) { EnableRaisingEvents = true };
        this.watcher.Changed += (_, _) => this.Knocked?.Invoke(this, EventArgs.Empty);
        this.watcher.Created += (_, _) => this.Knocked?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Knocked;

    private static string KnockPath => Path.Combine(DesktopFolders.Data, "knock");

    public static SingleInstance? TryClaim()
    {
        Directory.CreateDirectory(DesktopFolders.Data);
        try
        {
            return new SingleInstance(new FileStream(Path.Combine(DesktopFolders.Data, "running"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
        }
        catch (IOException)
        {
            File.WriteAllText(KnockPath, string.Empty);
            return null;
        }
    }

    public void Dispose()
    {
        this.watcher.Dispose();
        this.claim.Dispose();
    }
}
