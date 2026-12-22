namespace DynIsland;

/// <summary>Running timers store a UTC deadline. Paused timers store just the time left.</summary>
internal sealed class Countdown(AppSettings settings)
{
    public bool Paused => settings.TimerPausedRemaining.HasValue;
    public bool Active => Paused || settings.TimerEndsAtUtc.HasValue;

    public TimeSpan Remaining(DateTime now)
    {
        var left = settings.TimerPausedRemaining ?? (settings.TimerEndsAtUtc - now) ?? TimeSpan.Zero;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    public bool Start(TimeSpan duration, DateTime now)
    {
        if (duration <= TimeSpan.Zero || duration > TimeSpan.FromDays(1)) return false;
        settings.TimerMinutes = duration.TotalMinutes;
        settings.TimerPausedRemaining = null;
        settings.TimerEndsAtUtc = now + duration;
        return true;
    }

    public bool TogglePause(DateTime now)
    {
        var left = Remaining(now);
        if (left == TimeSpan.Zero) return false;
        if (Paused)
        {
            settings.TimerEndsAtUtc = now + left;
            settings.TimerPausedRemaining = null;
        }
        else
        {
            settings.TimerPausedRemaining = left;
            settings.TimerEndsAtUtc = null;
        }
        return true;
    }

    public void Cancel()
    {
        settings.TimerEndsAtUtc = null;
        settings.TimerPausedRemaining = null;
    }

    public bool TryFinish(DateTime now)
    {
        if (!Active || Remaining(now) > TimeSpan.Zero) return false;
        Cancel();
        return true;
    }
}
