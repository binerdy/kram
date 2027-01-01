using Android.Content;
using Kram.App.Foundation;
using Kram.App.Settings;

namespace Kram.Android;

// An alarm of Android wakes Kram once a day, so nothing has to run in the background.
internal sealed class AndroidReminder(KramApplication application) : IReminder
{
    // Android forgets alarms when it restarts, and every alarm rings only once.
    public static void Renew(Context context, AppSettings settings)
    {
        if (settings.ReminderTime is { } time)
        {
            SetAlarm(context, time);
        }
    }

    public async Task TurnOnAsync(TimeOnly time)
    {
        if (application.Screen is not { } screen || !await screen.AskForAsync(global::Android.Manifest.Permission.PostNotifications))
        {
            throw new InvalidOperationException(Texts.Get("reminder.notAllowed"));
        }

        SetAlarm(application, time);
    }

    public Task TurnOffAsync()
    {
        AlarmsOf(application).Cancel(CreateWakeUp(application));
        return Task.CompletedTask;
    }

    private static void SetAlarm(Context context, TimeOnly time)
    {
        var now = TimeProvider.System.GetUtcNow().ToLocalTime();
        var today = now - now.TimeOfDay + time.ToTimeSpan();
        var next = today > now ? today : today.AddDays(1);
        AlarmsOf(context).SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, next.ToUnixTimeMilliseconds(), CreateWakeUp(context));
    }

    private static AlarmManager AlarmsOf(Context context) => (AlarmManager)context.GetSystemService(Context.AlarmService)!;

    private static PendingIntent CreateWakeUp(Context context)
    {
        using var intent = new Intent(context, typeof(ReminderReceiver)).SetAction(ReminderReceiver.Remind);
        return PendingIntent.GetBroadcast(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }
}
