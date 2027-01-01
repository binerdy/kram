using Kram.App.Foundation;
using Kram.App.Frame;

namespace Kram.App.Devices;

// The ways to get a code from another device into this one. Null if the person changed their mind.
public static class CodeEntry
{
    public static async Task<string?> ScanAsync(Workspace workspace)
    {
        string? scanned = null;
        await workspace.Activity.RunAsync("code.scanning", async cancellation => scanned = await workspace.Platform.ScanCodeAsync(cancellation));
        return scanned;
    }

    public static async Task<string?> TypeAsync(Workspace workspace, string help, CancellationToken cancellation)
    {
        var question = new Question { Title = Texts.Get("code.enter"), Message = help, InputLabel = Texts.Get("code.code") };
        return await workspace.Dialogs.AskAsync(question, cancellation) ? question.Input : null;
    }
}
