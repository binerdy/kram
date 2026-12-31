using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Opening;

namespace Kram.App.Opening;

public sealed partial class ClosedPage : Page
{
    private readonly Workspace workspace;

    public ClosedPage(Workspace workspace)
    {
        this.workspace = workspace;
        this.AsksForCode = !this.CanTouch;
    }

    public override string Title => "Kram";

    public bool CanTouch => this.workspace.Door.Passkey is not null;

    [ObservableProperty]
    public partial bool AsksForCode { get; private set; }

    [ObservableProperty]
    public partial string Code { get; set; } = string.Empty;

    [RelayCommand]
    private void AskForCode() => this.AsksForCode = true;

    [RelayCommand]
    private async Task TouchAsync()
    {
        if (await this.workspace.Activity.RunAsync("opening.touch", async cancellation =>
            this.workspace.Enter(this.workspace.Door.Open(await this.workspace.Hinkelstein.AskForSecretAsync(this.workspace.Door.Passkey!, cancellation)))))
        {
            this.workspace.ShowNotes();
        }
    }

    [RelayCommand]
    private async Task UseCodeAsync()
    {
        if (await this.workspace.Activity.RunAsync("opening.busy", _ =>
        {
            var code = RecoveryCode.Read(this.Code) ?? throw new OpeningException(OpeningProblem.WrongRecoveryCode);
            this.workspace.Enter(this.workspace.Door.Open(code));
            return Task.CompletedTask;
        }))
        {
            this.workspace.ShowNotes();
        }
    }
}
