using System.Reflection;

namespace Kram.App.Foundation;

public static class AppVersion
{
    public static string Installed { get; } = typeof(AppVersion).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];
}
