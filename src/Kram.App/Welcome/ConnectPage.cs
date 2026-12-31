using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;

namespace Kram.App.Welcome;

public sealed partial class ConnectPage(Workspace workspace) : Page
{
    public override string Title => Texts.Get("connect.title");

    // True if from now on the YubiKey opens Kram.
    public static Task<bool> ConnectAsync(Workspace workspace) => workspace.Activity.RunAsync(
        "opening.touch",
        async cancellation => workspace.Door.Add(await workspace.Hinkelstein.CreatePasskeyAsync(cancellation), workspace.Open.Key));

    [RelayCommand]
    private async Task ConnectAsync()
    {
        if (await ConnectAsync(workspace))
        {
            workspace.ShowNotes();
        }
    }

    [RelayCommand]
    private void Later() => workspace.ShowNotes();
}
