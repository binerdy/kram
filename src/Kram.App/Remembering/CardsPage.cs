using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Notes;

namespace Kram.App.Remembering;

public sealed partial class CardsPage(Workspace workspace) : Page
{
    public override string Title => Texts.Get("cards.title");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaiting), nameof(Status))]
    public partial int Waiting { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTopics))]
    public partial IReadOnlyList<TopicRow> Topics { get; private set; } = [];

    public bool HasWaiting => this.Waiting > 0;

    public bool HasTopics => this.Topics.Count > 0;

    public bool HasNoReminder => this.HasTopics && workspace.Settings.Current.ReminderTime is null;

    public string Status
    {
        get
        {
            if (this.HasWaiting)
            {
                return Texts.Format("cards.waiting", this.Waiting);
            }

            return Texts.Get(workspace.Open.Cards.All.Count > 0 ? "cards.nothing" : "cards.none");
        }
    }

    public override void Refresh()
    {
        var open = workspace.Open;
        this.Waiting = open.Today.Count;
        var perNote = open.Cards.All.CountBy(card => card.NoteId).ToDictionary();
        var rows = new List<TopicRow>();
        foreach (var note in open.Notebook.All)
        {
            var beneath = new HashSet<string>(open.Web.Beneath(note.Id)) { note.Id };
            var count = beneath.Sum(id => perNote.GetValueOrDefault(id));
            if (count > 0)
            {
                rows.Add(new TopicRow(new NoteItem(note).Name, beneath, count));
            }
        }

        this.Topics = [.. rows.OrderByDescending(row => row.Count).ThenBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)];
        this.OnPropertyChanged(nameof(this.Status));
        this.OnPropertyChanged(nameof(this.HasNoReminder));
    }

    public override void Receive() => this.Refresh();

    [RelayCommand]
    private void Begin() => workspace.Navigator.Go(new StudyPage(workspace, workspace.Open.Today));

    [RelayCommand]
    private void Practise(TopicRow row) => workspace.Navigator.Go(new StudyPage(workspace, workspace.Open.Plan.About(row.NoteIds)));

    [RelayCommand]
    private void SetReminder() => workspace.Navigator.Start(new Settings.SettingsPage(workspace));
}
