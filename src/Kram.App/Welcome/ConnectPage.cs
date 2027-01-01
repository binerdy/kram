using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Opening;

namespace Kram.App.Welcome;

public sealed partial class ConnectPage(Workspace workspace) : Page
{
    public override string Title => Texts.Get("connect.title");

    // True if from now on the YubiKey opens Kram.
    public static async Task<bool> ConnectAsync(Workspace workspace)
    {
        var isConnected = false;
        var isChosen = true;
        await workspace.Activity.RunAsync("opening.touch", async cancellation =>
        {
            try
            {
                workspace.Door.Add(await workspace.Hinkelstein.CreatePasskeyAsync(cancellation), workspace.Open.Key);
                isConnected = true;
            }
            catch (OpeningException problem) when (problem.Problem == OpeningProblem.HinkelsteinIsNotChosen)
            {
                isChosen = false;
            }
        });

        if (!isChosen)
        {
            await ChooseAsync(workspace);
        }

        return isConnected;
    }

    private static async Task ChooseAsync(Workspace workspace)
    {
        var question = new Question { Title = Texts.Get("connect.choose"), Message = Texts.Get("opening.HinkelsteinIsNotChosen"), Accept = Texts.Get("connect.settings") };
        if (await workspace.Dialogs.AskAsync(question, CancellationToken.None))
        {
            workspace.Platform.ChooseHinkelstein();
        }
    }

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
