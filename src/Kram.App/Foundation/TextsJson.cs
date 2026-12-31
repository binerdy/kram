using System.Text.Json.Serialization;

namespace Kram.App.Foundation;

[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class TextsJson : JsonSerializerContext;
