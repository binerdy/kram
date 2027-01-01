using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;

namespace Kram.App.Overview;

// Zoomed out: fields and topics instead of single notes.
public sealed partial class OverviewPage : Page
{
    private readonly Workspace workspace;

    public OverviewPage(Workspace workspace)
    {
        this.workspace = workspace;
        this.Level = this.Levels[0];
    }

    public override string Title => Texts.Get("overview.title");

    public IReadOnlyList<Option<Level>> Levels { get; } = [.. Enum.GetValues<Level>().Select(level => new Option<Level>(Texts.Get($"overview.{level}"), level))];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Help))]
    public partial Option<Level> Level { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial IReadOnlyList<TopicCard> Cards { get; private set; } = [];

    public string Help => Texts.Get($"overview.{this.Level.Value}Help");

    public bool IsEmpty => this.Cards.Count == 0;

    public override void Refresh()
    {
        var web = this.workspace.Open.Web;
        var notes = this.Level.Value switch
        {
            Overview.Level.Fields => web.Fields,
            Overview.Level.Topics => web.Topics,
            _ => web.Unlinked,
        };
        this.Cards = [.. notes.Select(note => TopicCard.From(note, web))];
    }

    public override void Receive() => this.Refresh();

    partial void OnLevelChanged(Option<Level> value) => this.Refresh();

    [RelayCommand]
    private void Open(TopicCard card) => this.workspace.ShowNote(card.Note.Id);
}
