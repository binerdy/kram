using Android.Content.PM;
using Android.Net.Wifi;
using Android.Views;
using Avalonia.Android;
using Kram.App.Frame;

namespace Kram.Android;

[Activity(
    Name = "io.github.binerdy.kram.MainActivity",
    Exported = true,
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density,
    WindowSoftInputMode = SoftInput.AdjustResize)]
public sealed class MainActivity : AvaloniaMainActivity
{
    private TaskCompletionSource<bool>? permission;
    private WifiManager.MulticastLock? hearing;

    private static Workspace? Workspace => (Avalonia.Application.Current as App.App)?.Workspace;

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        this.permission?.TrySetResult(grantResults is [Permission.Granted, ..]);
    }

    // Avalonia takes the back key for Escape, so one press would close a question and then leave Kram too.
    public override bool DispatchKeyEvent(KeyEvent? e) => e?.KeyCode == Keycode.Back
        ? e.Dispatch(this, this.Window!.DecorView.KeyDispatcherState, this)
        : base.DispatchKeyEvent(e);

    public Task<bool> AskForAsync(string wanted)
    {
        if (this.CheckSelfPermission(wanted) == Permission.Granted)
        {
            return Task.FromResult(true);
        }

        this.permission?.TrySetResult(false);
        this.permission = new TaskCompletionSource<bool>();
        this.RequestPermissions([wanted], requestCode: 0);
        return this.permission.Task;
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Android keeps a picture of every recent app on the disk, and notes must not be readable there.
        this.SetRecentsScreenshotEnabled(false);
        ((KramApplication)this.Application!).Screen = this;
        this.BackRequested += (_, back) => back.Handled = Workspace?.GoBack() ?? false;
    }

    // Phones drop network broadcasts to save power unless an app asks for them.
    protected override void OnResume()
    {
        base.OnResume();
        this.hearing = ((WifiManager)this.GetSystemService(WifiService)!).CreateMulticastLock("kram");
        this.hearing?.Acquire();
    }

    protected override void OnPause()
    {
        this.hearing?.Release();
        this.hearing?.Dispose();
        this.hearing = null;
        Workspace?.Navigator.Current?.Save();
        base.OnPause();
    }

    protected override void OnDestroy()
    {
        var application = (KramApplication)this.Application!;
        if (application.Screen == this)
        {
            application.Screen = null;
        }

        base.OnDestroy();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.hearing?.Dispose();
        }

        base.Dispose(disposing);
    }
}
