using System;

namespace LumenSante.Runtime
{
    // Calls are advanced by the game tick. The same guard owns timeout and cancellation.
    internal sealed class ResidenceActivity
    {
        int started, timeout;
        Action rollback;
        internal void Begin(int now, Action cancel, int timeoutMs = 10000)
        { started = now; rollback = cancel; timeout = timeoutMs; }
        internal void Finish() => rollback = null;
        internal void Cancel()
        {
            var undo = rollback;
            Finish();
            undo?.Invoke();
        }
        internal bool Tick(int now, bool valid, Func<bool> advance)
        {
            if (rollback == null) return false;
            if (!valid || unchecked(now-started) > timeout) { Cancel(); return false; }
            try
            {
                if (advance()) Finish();
                return true;
            }
            catch { Cancel(); throw; }
        }
        internal static DateTime Wake(DateTime now,int hour,int minute)
        {
            if (hour < 0 || hour > 23 || minute < 0 || minute > 59) throw new ArgumentOutOfRangeException();
            var time = now.Date.AddHours(hour).AddMinutes(minute);
            return time <= now ? time.AddDays(1) : time;
        }
    }
}
