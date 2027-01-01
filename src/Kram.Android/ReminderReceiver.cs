using Android.Content;
using Kram.App.Foundation;
using Kram.App.Frame;
using Kram.App.Settings;
using Kram.Core.Remembering;

namespace Kram.Android;

[BroadcastReceiver(Name = "io.github.binerdy.kram.ReminderReceiver", Exported = false)]
[IntentFilter([Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced])]
public sealed class ReminderReceiver : BroadcastReceiver
{
    internal const string Remind = "io.github.binerdy.kram.REMIND";

    private const string Channel = "reminder";

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null)
        {
            return;
        }

        var folder = AndroidPlatform.FolderOf(context);
        AndroidReminder.Renew(context, new SettingsFile(folder).Current);
        var waiting = WaitingCards.Read(Path.Combine(folder, OpenKram.WaitingFile)).CountOn(Schedule.DayOf(TimeProvider.System.GetUtcNow(), TimeZoneInfo.Local));
        if (intent?.Action == Remind && waiting > 0)
        {
            Show(context, Texts.Format("reminder.waiting", waiting));
        }
    }

    private static void Show(Context context, string text)
    {
        var notifications = (NotificationManager)context.GetSystemService(Context.NotificationService)!;
        using var channel = new NotificationChannel(Channel, Texts.Get("settings.reminder"), NotificationImportance.Default);
        notifications.CreateNotificationChannel(channel);

        using var start = new Intent(context, typeof(MainActivity));
        using var notification = new Notification.Builder(context, Channel)
            .SetSmallIcon(Resource.Drawable.reminder)
            .SetContentTitle(text)
            .SetContentIntent(PendingIntent.GetActivity(context, 0, start, PendingIntentFlags.Immutable))
            .SetAutoCancel(true)
            .Build();
        notifications.Notify(0, notification);
    }
}
