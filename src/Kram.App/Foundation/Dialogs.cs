using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Kram.App.Foundation;

public sealed partial class Dialogs : ObservableObject
{
    private readonly ObservableCollection<Question> open = [];

    [ObservableProperty]
    public partial Question? Current { get; private set; }

    public async Task<bool> AskAsync(Question question, CancellationToken cancellation)
    {
        this.open.Add(question);
        this.Current = question;
        try
        {
            await using var registration = cancellation.Register(question.No);
            return await question.Answer;
        }
        finally
        {
            this.open.Remove(question);
            this.Current = this.open.LastOrDefault();
        }
    }

    public void CloseAll()
    {
        foreach (var question in this.open.ToList())
        {
            question.No();
        }
    }
}
