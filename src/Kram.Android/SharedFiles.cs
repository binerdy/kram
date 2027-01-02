using Android.Content;
using AndroidX.Core.Content;

namespace Kram.Android;

// The only folder from which we hand files to the installer.
[ContentProvider(
    ["io.github.binerdy.kram.files"],
    Name = "io.github.binerdy.kram.SharedFiles",
    Exported = false,
    GrantUriPermissions = true)]
[global::Android.App.MetaData("android.support.FILE_PROVIDER_PATHS", Resource = "@xml/shared_files")]
internal sealed class SharedFiles : FileProvider
{
    private const string Authority = "io.github.binerdy.kram.files";

    public static string FolderOf(Context context) => Directory.CreateDirectory(Path.Combine(context.CacheDir!.AbsolutePath, "shared")).FullName;

    public static string PathOf(Context context, string name) => Path.Combine(FolderOf(context), name);

    public static global::Android.Net.Uri AddressOf(Context context, string path)
    {
        using var file = new Java.IO.File(path);
        return GetUriForFile(context, Authority, file)!;
    }
}
