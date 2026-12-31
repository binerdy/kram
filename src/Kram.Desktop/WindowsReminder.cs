using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using Kram.App.Foundation;

namespace Kram.Desktop;

// A task of Windows starts Kram once a day with one argument, so nothing has to run in the background.
internal sealed class WindowsReminder(string taskName = "Kram reminder") : IReminder
{
    public const string Argument = "--remind";

    private static readonly XNamespace Schema = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    public async Task TurnOnAsync(TimeOnly time)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xml");
        try
        {
            await File.WriteAllTextAsync(path, Describe(time, Environment.ProcessPath!), Encoding.Unicode);
            await RunAsync("/Create", "/F", "/TN", taskName, "/XML", path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    public Task TurnOffAsync() => RunAsync("/Delete", "/F", "/TN", taskName);

    internal static string Describe(TimeOnly time, string program)
    {
        var task = new XElement(
            Schema + "Task",
            new XAttribute("version", "1.2"),
            new XElement(
                Schema + "Triggers",
                new XElement(
                    Schema + "CalendarTrigger",
                    new XElement(Schema + "StartBoundary", $"2026-01-01T{time.ToString("HH:mm:ss", CultureInfo.InvariantCulture)}"),
                    new XElement(Schema + "ScheduleByDay", new XElement(Schema + "DaysInterval", 1)))),
            new XElement(
                Schema + "Settings",
                new XElement(Schema + "DisallowStartIfOnBatteries", false),
                new XElement(Schema + "StopIfGoingOnBatteries", false),
                new XElement(Schema + "StartWhenAvailable", true)),
            new XElement(
                Schema + "Actions",
                new XElement(Schema + "Exec", new XElement(Schema + "Command", program), new XElement(Schema + "Arguments", Argument))));
        return $"<?xml version=\"1.0\" encoding=\"UTF-16\"?>{Environment.NewLine}{task}";
    }

    private static async Task RunAsync(params string[] arguments)
    {
        var program = Path.Combine(Environment.SystemDirectory, "schtasks.exe");
        using var process = Process.Start(new ProcessStartInfo(program, arguments) { CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true })!;
        var output = process.StandardOutput.ReadToEndAsync();
        var problem = await process.StandardError.ReadToEndAsync();
        await output;
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
        {
            throw new IOException(problem.Trim());
        }
    }
}
