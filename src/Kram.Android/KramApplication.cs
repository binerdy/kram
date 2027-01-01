using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace Kram.Android;

[Application(AllowBackup = false, DataExtractionRules = "@xml/data_extraction_rules", Icon = "@mipmap/icon", Label = "Kram", SupportsRtl = true, Theme = "@style/Kram")]
public sealed class KramApplication(nint handle, JniHandleOwnership ownership) : AvaloniaAndroidApplication<App.App>(handle, ownership)
{
    // Null while nobody looks at Kram.
    public MainActivity? Screen { get; set; }

    public override void OnCreate()
    {
        App.App.CreatePlatform = () => new AndroidPlatform(this);
        base.OnCreate();
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) => base.CustomizeAppBuilder(builder).WithInterFont();
}
