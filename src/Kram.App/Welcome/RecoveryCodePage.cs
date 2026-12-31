using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.Core.Opening;

namespace Kram.App.Welcome;

public sealed partial class RecoveryCodePage : Page
{
    private const int CheckedCharacters = 4;

    private readonly Workspace workspace;
    private readonly RecoveryCode code;

    private RecoveryCodePage(Workspace workspace, bool replacesFormer)
    {
        this.workspace = workspace;
        this.code = RecoveryCode.Create();
        this.Code = this.code.ToString();
        this.ReplacesFormer = replacesFormer;
    }

    public override string Title => Texts.Get(this.ReplacesFormer ? "recovery.newTitle" : "recovery.title");

    public string Accept => Texts.Get(this.ReplacesFormer ? "recovery.replace" : "next");

    public string Code { get; }

    public bool ReplacesFormer { get; }

    [ObservableProperty]
    public partial string LastCharacters { get; set; } = string.Empty;

    // Typing the end of the code proves that it was written down.
    private bool IsWrittenDown => this.LastCharacters.Trim().Equals(this.Code[^CheckedCharacters..], StringComparison.OrdinalIgnoreCase);

    public static RecoveryCodePage ForNewNotes(Workspace workspace) => new(workspace, replacesFormer: false);

    // Null if Hinkelstein did not open the door. It is asked even while Kram is open: whoever sits down at an open Kram must not get a code of their own.
    public static async Task<RecoveryCodePage?> ForOpenNotesAsync(Workspace workspace)
    {
        var isAllowed = await workspace.Activity.RunAsync("opening.touch", async cancellation =>
            workspace.Door.Open(await workspace.Hinkelstein.AskForSecretAsync(workspace.Door.Passkey!, cancellation)).Dispose());
        return isAllowed ? new RecoveryCodePage(workspace, replacesFormer: true) : null;
    }

    [RelayCommand]
    private async Task FinishAsync()
    {
        if (!this.IsWrittenDown)
        {
            this.workspace.Activity.Warn(Texts.Get("recovery.wrongEnd"));
        }
        else if (this.ReplacesFormer)
        {
            await this.ReplaceAsync();
        }
        else
        {
            this.workspace.Enter(this.workspace.Door.Create(this.code));
            this.workspace.Navigator.Start(new ConnectPage(this.workspace));
        }
    }

    [RelayCommand]
    private void Cancel() => this.workspace.Navigator.Back();

    private async Task ReplaceAsync()
    {
        if (await this.workspace.Activity.RunAsync("recovery.replacing", _ =>
        {
            this.workspace.Door.Replace(this.code, this.workspace.Open.Key);
            return Task.CompletedTask;
        }))
        {
            this.workspace.Navigator.Back();
            this.workspace.Activity.Tell(Texts.Get("recovery.replaced"));
        }
    }
}
