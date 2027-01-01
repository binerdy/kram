using System.Collections.Concurrent;
using System.Text.Json;
using Kram.Core.Foundation.Sealing;
using Kram.Core.Foundation.Storage;

namespace Kram.Core.Syncing;

// The linked devices, and what this one has in common with each of them.
public sealed class DeviceList
{
    private readonly string path;
    private readonly SealingKey key;
    private readonly SealedFolder folder;
    private readonly ConcurrentDictionary<string, LinkedDevice> devices;
    private readonly ConcurrentDictionary<string, AgreedTexts> agreed = [];

    public DeviceList(string path, SealingKey key)
    {
        this.path = path;
        this.key = key;
        this.folder = new SealedFolder(path, key);
        this.devices = new(this.folder.ReadAll().ToDictionary(stored => stored.Name, stored => JsonSerializer.Deserialize<LinkedDevice>(stored.Text)!));
    }

    public event EventHandler? Changed;

    public IReadOnlyList<LinkedDevice> All => [.. this.devices.Values.OrderBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase)];

    public LinkedDevice? Find(string id) => this.devices.GetValueOrDefault(id);

    public void Keep(LinkedDevice device)
    {
        this.folder.Write(device.Id, JsonSerializer.Serialize(device));
        this.devices[device.Id] = device;
        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    // The notes stay on both devices. They only stop passing them on.
    public void Remove(string id)
    {
        this.folder.Delete(id);
        this.devices.TryRemove(id, out _);
        this.agreed.TryRemove(id, out _);
        if (Directory.Exists(this.PathOf(id)))
        {
            Directory.Delete(this.PathOf(id), recursive: true);
        }

        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    internal AgreedTexts AgreedWith(string id) => this.agreed.GetOrAdd(id, other => new AgreedTexts(new SealedFolder(this.PathOf(other), this.key.For(other))));

    private string PathOf(string id) => Path.Combine(this.path, id);
}
