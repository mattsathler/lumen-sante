using System;

namespace LumenSante.Startup
{
    // The host dispatches scripts sequentially. Wait for the loader without blocking a tick.
    internal sealed class MapStartup
    {
        private readonly Action<string> log;
        private int? requested;
        private bool finished;

        internal MapStartup(Action<string> log) { this.log=log; }

        internal bool CanContinue(int now, Action<MapStartup> schedule)
        {
            if (finished) return true;
            if (!requested.HasValue)
            {
                requested=now;
                schedule(this);
                return false;
            }
            if (unchecked(now-requested.Value)<2500) return false;
            finished=true;
            log("MP map loader did not respond. Continuing startup with current maps.");
            return true;
        }

        internal void Run(Func<bool> active, Action load)
        {
            if (finished || !requested.HasValue) return;
            try
            {
                if (active()) { log("MP apartment map already active."); return; }
                log("Requesting MP maps for the Story Mode session.");
                var timer=System.Diagnostics.Stopwatch.StartNew();
                load();
                log($"MP map request returned in {timer.ElapsedMilliseconds} ms. Wild Oats IPL active={active()}.");
            }
            catch (Exception e) { log("MP map startup failed. Continuing with current maps: "+e.Message); }
            finally { finished=true; }
        }
    }
}
