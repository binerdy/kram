using System.Text.Json;
using Kram.Core.Foundation.Storage;

namespace Kram.Core.Models;

// Sealed like the notes, because of the key.
public sealed class ServiceFile(SealedFolder folder)
{
    private const string Name = "service";

    public ModelService? Current { get; private set; } = folder.ReadAll().Where(stored => stored.Name == Name).Select(stored => JsonSerializer.Deserialize<ModelService>(stored.Text)).FirstOrDefault();

    public void Keep(ModelService service)
    {
        folder.Write(Name, JsonSerializer.Serialize(service));
        this.Current = service;
    }

    public void Forget()
    {
        folder.Delete(Name);
        this.Current = null;
    }
}
