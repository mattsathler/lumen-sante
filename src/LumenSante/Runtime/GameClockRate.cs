using System;
using System.Diagnostics;
using System.Globalization;

namespace LumenSante.Runtime
{
    internal sealed class GameClockRate : IDisposable
    {
        private const int Factor = 4;
        private readonly Func<int> read;
        private readonly Action<int> write;
        private readonly Action<string> log;
        private readonly string key;
        private string claim;
        private int baseline;
        private int applied;

        internal GameClockRate(Func<int> read, Action<int> write, Action<string> log)
        {
            this.read = read;
            this.write = write;
            this.log = log;
            // SHVDN may replace the script AppDomain on reload. Keep ownership only in this process.
            using (var process = Process.GetCurrentProcess())
                key = "LUMENSANTE_CLOCK_" + process.Id;
        }

        internal void Activate()
        {
            if (claim != null) return;
            try
            {
                int current = read();
                if (current <= 0) throw new InvalidOperationException("Invalid minute duration " + current);
                string previous = Environment.GetEnvironmentVariable(key);
                bool inherited = previous != null && previous.StartsWith(
                    (current / Factor).ToString(CultureInfo.InvariantCulture) + ":", StringComparison.Ordinal)
                    && current % Factor == 0;
                baseline = inherited ? current / Factor : current;
                applied = checked(baseline * Factor);
                string token = baseline.ToString(CultureInfo.InvariantCulture) + ":" + Guid.NewGuid().ToString("N");
                Environment.SetEnvironmentVariable(key, token);
                claim = token;
                if (!inherited)
                {
                    write(applied);
                    if (read() != applied) throw new InvalidOperationException("Rate verification failed.");
                }
                Report($"baseline={baseline}, applied={applied} ms/min, inherited={inherited}");
            }
            catch (Exception error)
            {
                Report("activation failed: " + error.Message);
                Restore(true);
            }
        }

        public void Dispose() => Restore(false);

        private void Restore(bool rollback)
        {
            if (claim == null) return;
            try
            {
                if (Environment.GetEnvironmentVariable(key) != claim)
                {
                    claim = null;
                    return;
                }
                // A setter can throw after changing the clock, even when readback is unavailable.
                if (rollback || read() == applied)
                {
                    write(baseline);
                    if (read() != baseline) throw new InvalidOperationException("Restore verification failed.");
                    Report($"restored={baseline} ms/min");
                }
                else Report("rate changed externally, preserving current value.");
                Environment.SetEnvironmentVariable(key, null);
                claim = null;
            }
            catch (Exception error)
            {
                Report("restore failed: " + error.Message);
            }
        }

        private void Report(string message)
        {
            try { log("Clock rate " + message); }
            catch { }
        }
    }
}
