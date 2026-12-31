using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Kram.App.Foundation;

public sealed partial class Navigator : ObservableObject
{
    private readonly Stack<Page> visited = [];

    [ObservableProperty]
    public partial Page? Current { get; private set; }

    public bool CanGoBack => this.visited.Count > 0;

    public Page? Root => this.visited.LastOrDefault() ?? this.Current;

    public void Start(Page page)
    {
        foreach (var left in this.visited)
        {
            left.Leave();
        }

        this.visited.Clear();
        this.Show(page);
    }

    public void Go(Page page)
    {
        var from = this.Current;
        this.Show(page);
        if (from is not null)
        {
            this.visited.Push(from);
            this.OnPropertyChanged(nameof(this.CanGoBack));
        }
    }

    [RelayCommand]
    public void Back()
    {
        if (this.visited.TryPop(out var previous))
        {
            this.Show(previous);
        }
    }

    private void Show(Page page)
    {
        this.Current?.Leave();
        page.Refresh();
        this.Current = page;
        this.OnPropertyChanged(nameof(this.CanGoBack));
    }
}
