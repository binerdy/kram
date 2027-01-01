using Android.Content;
using Android.Content.PM;
using AndroidX.Activity;
using AndroidX.Camera.Core;
using AndroidX.Camera.Core.ResolutionSelector;
using AndroidX.Camera.View;
using Java.Util.Concurrent;
using Kram.App.Foundation;
using Activity = Android.App.Activity;
using Camera = Android.Manifest.Permission;
using Size = Android.Util.Size;

namespace Kram.Android;

// Shows the camera until a QR code is in sight or the user closes it.
[Activity(
    Name = "io.github.binerdy.kram.CodeScanner",
    Exported = false,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public sealed class CodeScanner : ComponentActivity, ImageAnalysis.IAnalyzer
{
    private const int PermissionRequest = 4711;

    private static TaskCompletionSource<string?>? request;

    private readonly CodeReader reader = new();
    private readonly IExecutorService worker = Executors.NewSingleThreadExecutor()!;
    private TaskCompletionSource<string?> found = new();

    public static async Task<string?> ScanAsync(Activity owner, CancellationToken cancellation)
    {
        var found = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        request = found;
        using var intent = new Intent(owner, typeof(CodeScanner));
        owner.StartActivity(intent);
        await using var stop = cancellation.Register(() => found.TrySetResult(null));
        return await found.Task;
    }

    public void Analyze(IImageProxy? p0)
    {
        using var picture = p0!;
        var brightness = picture.GetPlanes()![0];
        var values = new byte[brightness.Buffer!.Remaining()];
        brightness.Buffer.Get(values);
        if (this.reader.Read(values, brightness.RowStride, picture.Width, picture.Height) is { } text)
        {
            this.found.TrySetResult(text);
        }

        // The camera sends the next picture only after this one is closed.
        picture.Close();
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        if (this.MayUseCamera())
        {
            this.ShowCamera();
        }
        else
        {
            this.found.TrySetException(new IOException(Texts.Get("problem.camera")));
        }
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (Interlocked.Exchange(ref request, null) is not { } waiting)
        {
            this.Finish();
            return;
        }

        this.found = waiting;
        _ = this.CloseWhenFoundAsync();
        if (this.MayUseCamera())
        {
            this.ShowCamera();
        }
        else
        {
            this.RequestPermissions([Camera.Camera], PermissionRequest);
        }
    }

    protected override void OnDestroy()
    {
        this.found.TrySetResult(null);
        this.worker.Shutdown();
        base.OnDestroy();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.worker.Dispose();
        }

        base.Dispose(disposing);
    }

    private bool MayUseCamera() => this.CheckSelfPermission(Camera.Camera) == Permission.Granted;

    private async Task CloseWhenFoundAsync()
    {
        await ((Task)this.found.Task).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        this.RunOnUiThread(this.Finish);
    }

    private void ShowCamera()
    {
        // The usual 640 × 480 blurs the small squares of a long code.
        var sharp = new ResolutionSelector.Builder()
            .SetResolutionStrategy(new ResolutionStrategy(new Size(1280, 720), ResolutionStrategy.FallbackRuleClosestHigherThenLower))!
            .Build();
        var camera = new LifecycleCameraController(this) { ImageAnalysisResolutionSelector = sharp };
        camera.SetEnabledUseCases(CameraController.ImageAnalysis);
        camera.SetImageAnalysisAnalyzer(this.worker, this);
        camera.BindToLifecycle(this);

        var view = this.LayoutInflater.Inflate(Resource.Layout.code_scanner, null)!;
        view.FindViewById<PreviewView>(Resource.Id.camera)!.Controller = camera;
        view.FindViewById<TextView>(Resource.Id.hint)!.Text = Texts.Get("code.scanning");
        var cancel = view.FindViewById<Button>(Resource.Id.cancel);
        cancel!.Text = Texts.Get("cancel");
        cancel.Click += (_, _) => this.found.TrySetResult(null);
        this.SetContentView(view);
    }
}
