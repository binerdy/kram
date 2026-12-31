using System.Text.Json;
using Kram.Core.Foundation.Storage;
using Kram.Core.Foundation.Texts;

namespace Kram.App.Settings;

public sealed class SettingsFile
{
    private readonly string path;

    public SettingsFile(string folder)
    {
        this.path = Path.Combine(folder, "settings.json");
        this.Current = this.Load();
        if (this.Current.DeviceId.Length == 0)
        {
            this.Change(settings => settings with { DeviceId = ReadableId.Create("device", "device", _ => false) });
        }
    }

    public event EventHandler? Changed;

    public AppSettings Current { get; private set; }

    public void Change(Func<AppSettings, AppSettings> change)
    {
        this.Current = change(this.Current);
        SafeFile.Write(this.path, JsonSerializer.SerializeToUtf8Bytes(this.Current, JsonSerializerOptions.Web));
        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    private AppSettings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllBytes(this.path), JsonSerializerOptions.Web) ?? new AppSettings();
        }
        catch (Exception exception) when (exception is IOException or JsonException)
        {
            return new AppSettings();
        }
    }
}
