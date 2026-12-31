using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Opening;

namespace Kram.App.Welcome;

public sealed partial class RecoveryCodePage(Workspace workspace, RecoveryCode code) : Page
{
    private const int CheckedCharacters = 4;

    public override string Title => Texts.Get("recovery.title");

    public string Code { get; } = code.ToString();

    [ObservableProperty]
    public partial string LastCharacters { get; set; } = string.Empty;

    // Typing the end of the code proves that it was written down.
    private bool IsWrittenDown => this.LastCharacters.Trim().Equals(this.Code[^CheckedCharacters..], StringComparison.OrdinalIgnoreCase);

    [RelayCommand]
    private void Finish()
    {
        if (this.IsWrittenDown)
        {
            workspace.Enter(workspace.Door.Create(code));
            workspace.Navigator.Start(new ConnectPage(workspace));
        }
        else
        {
            workspace.Activity.Warn(Texts.Get("recovery.wrongEnd"));
        }
    }
}
