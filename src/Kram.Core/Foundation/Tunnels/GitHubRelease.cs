namespace Kram.Core.Foundation.Tunnels;

internal sealed record GitHubRelease(string TagName, IReadOnlyList<GitHubAsset> Assets);
