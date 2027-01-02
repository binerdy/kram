using Avalonia.Controls;
using Avalonia.Threading;

namespace Kram.App.Notes;

public sealed partial class NoteReaderView : UserControl
{
    private const double NarrowBelow = 720;

    public NoteReaderView()
    {
        this.InitializeComponent();
        this.NoteText.Follow = target => _ = this.FollowAsync(target);
        this.Linking.PropertyChanged += (_, change) =>
        {
            if (change.Property == IsVisibleProperty && this.Linking.IsVisible)
            {
                Dispatcher.UIThread.Post(this.Linking.BringIntoView);
            }
        };
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        var isNarrow = e.NewSize.Width < NarrowBelow;
        if (isNarrow == this.BesideBelow.IsVisible)
        {
            return;
        }

        this.BesideRight.IsVisible = !isNarrow;
        this.BesideBelow.IsVisible = isNarrow;
        this.BesideScroll.Content = null;
        this.BesideBelow.Child = null;
        if (isNarrow)
        {
            this.BesideBelow.Child = this.Beside;
        }
        else
        {
            this.BesideScroll.Content = this.Beside;
        }
    }

    private async Task FollowAsync(string target)
    {
        var reader = this.DataContext as NoteReader;
        if (LinkWords.NoteIn(target) is { } id)
        {
            reader?.OpenCommand.Execute(id);
        }
        else if (target[0] == '#')
        {
            reader?.Page.ListTag(target[1..]);
        }
        else if (Uri.TryCreate(target, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp))
        {
            await TopLevel.GetTopLevel(this)!.Launcher.LaunchUriAsync(address);
        }
    }
}
