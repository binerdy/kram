using System.Text.Json.Serialization;

namespace Kram.Core.Foundation.Tunnels;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(GitHubRelease))]
[JsonSerializable(typeof(TunnelRelease))]
internal sealed partial class TunnelsJson : JsonSerializerContext;
