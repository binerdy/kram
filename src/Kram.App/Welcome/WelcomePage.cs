using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;

namespace Kram.App.Welcome;

public sealed partial class WelcomePage(Workspace workspace) : Page
{
    public override string Title => Texts.Get("welcome.title");

    [RelayCommand]
    private void Begin() => workspace.Navigator.Start(RecoveryCodePage.ForNewNotes(workspace));
}
