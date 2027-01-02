using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Kram.App.Frame;
using Kram.App.Notes;
using Kram.App.Welcome;
using Kram.Core.Notes;

namespace Kram.Tests.Support;

// The real app without a screen. Everybody shares one, so tests that use it run one after the other.
internal static class Stage
{
    private static readonly string Pictures = Path.Combine(Repository.Folder, ".artifacts", "screenshots");
    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(TestApp));

    public static Task Run(Func<Task> test) => Session.Dispatch(
        async () =>
        {
            await test();
            return true;
        },
        TestContext.Current.CancellationToken);

    public static string Begin(Workspace workspace)
    {
        workspace.Start();
        ((WelcomePage)workspace.Navigator.Current!).BeginCommand.Execute(null);
        var recovery = (RecoveryCodePage)workspace.Navigator.Current;
        recovery.LastCharacters = recovery.Code[^4..];
        recovery.FinishCommand.Execute(null);
        ((ConnectPage)workspace.Navigator.Current).LaterCommand.Execute(null);
        return recovery.Code;
    }

    public static NoteReader ReaderIn(Workspace workspace) => Assert.IsType<NoteReader>(Assert.IsType<NotesPage>(workspace.Navigator.Current).Pane);

    public static Note Fill(Notebook notebook)
    {
        var philosophy = notebook.Save(new Note { Name = "Philosophy" });
        var logic = notebook.Save(new Note { Name = "Logic", Text = "How to think without fooling yourself.", Links = [new Link(LinkKind.PartOf, philosophy.Id, "Philosophy")] });
        var fallacies = notebook.Save(new Note { Name = "Informal fallacies", Text = "Errors in what an argument says, not in its form.", Links = [new Link(LinkKind.PartOf, logic.Id, "Logic")] });
        var relevance = notebook.Save(new Note { Name = "Relevance", Kind = NoteKind.Principle, Text = "A reason is relevant if it makes the claim more likely." });
        var argument = notebook.Save(new Note { Name = "Argument", Text = "Reasons that support a claim." });
        var straw = notebook.Save(new Note { Name = "Straw man", Text = "A fallacy: attacking a weaker version of what was said.", Links = [new Link(LinkKind.PartOf, fallacies.Id, "Informal fallacies")] });
        var book = notebook.Save(new Note { Name = "Introduction to Logic", Kind = NoteKind.Source, Text = "A classic. #exam https://example.com/logic", Source = new SourceDetails("Book", "Irving Copi", "1953") });
        notebook.Save(new Note { Name = "Ad hominem", Text = "A fallacy that distracts by attacking the person." });
        notebook.Save(new Note { Name = "Sourdough", Text = "Flour, water, time." });
        return notebook.Save(new Note
        {
            Name = "Red herring",
            Description = "A new topic that leads away from the question",
            Text = $"An argument that **distracts** from the question instead of answering it. It works because the new topic is more interesting or easier.\n\n## How to spot it\n\n- Ask: does this help to answer the question?\n- Compare it with {LinkMarkdown.Print("relevance", relevance.Id)}.\n\n> The name comes from strong-smelling smoked fish that led dogs off a trail.\n\n#exam #debate",
            Links =
            [
                new Link(LinkKind.PartOf, fallacies.Id, "Informal fallacies"),
                new Link(LinkKind.BuildsOn, relevance.Id, "Relevance"),
                new Link(LinkKind.BuildsOn, argument.Id, "Argument"),
                new Link(LinkKind.ComesFrom, book.Id, "Introduction to Logic"),
                new Link(LinkKind.Related, straw.Id, "Straw man", "both avoid the real argument"),
            ],
        });
    }

    public static Window Show(Workspace workspace, int width, int height)
    {
        var window = new Window { Width = width, Height = height, Content = new MainView { DataContext = new MainFrame(workspace) } };
        window.Show();
        return window;
    }

    public static void Save(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        using var picture = window.CaptureRenderedFrame();
        Assert.NotNull(picture);
        Directory.CreateDirectory(Pictures);
        picture.Save(Path.Combine(Pictures, $"{name}.png"), PngBitmapEncoderOptions.Default);
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S1144", Justification = "Called through reflection.")]
    private static class TestApp
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App.App>()
            .UseSkia()
            .WithInterFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
