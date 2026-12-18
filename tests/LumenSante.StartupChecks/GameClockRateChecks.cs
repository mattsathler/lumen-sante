using System;
using System.Collections.Generic;
using LumenSante.Runtime;

internal static partial class Program
{
    private static void GameClockRateChecks()
    {
        var messages = new List<string>();
        int rate = 2137, writes = 0;
        void Set(int value) { writes++; rate = value; }
        GameClockRate Create() => new GameClockRate(() => rate, Set, messages.Add);
        var first = Create();
        first.Activate();
        first.Activate();
        Assert(rate == 8548 && writes == 1 && messages.Count == 1 && messages[0].Contains("2137") &&
            messages[0].Contains("8548"), "clock applies once from the actual baseline");
        var reload = Create();
        reload.Activate();
        first.Dispose();
        Assert(rate == 8548 && writes == 1, "overlapping reload inherits clock ownership without stacking");
        reload.Dispose();
        reload.Dispose();
        Assert(rate == 2137 && writes == 2, "clock unload restores the original rate once");
        reload.Activate();
        Assert(rate == 8548, "clock reactivation starts from the restored baseline");
        rate = 3000;
        reload.Dispose();
        Assert(rate == 3000 && writes == 3, "clock preserves a later external adjustment");

        foreach (int invalid in new[] { int.MinValue, -1, 0, int.MaxValue / 4 + 1, int.MaxValue })
        {
            rate = invalid;
            using (var clock = Create()) clock.Activate();
            Assert(rate == invalid && writes == 3, "clock rejects invalid baseline " + invalid);
        }
        rate = int.MaxValue / 4;
        using (var clock = Create())
        {
            clock.Activate();
            Assert(rate == int.MaxValue - 3, "clock accepts largest safe baseline");
        }
        rate = 2000;
        int before = writes;
        using (var clock = new GameClockRate(() => throw new Exception("read"), Set, messages.Add))
            clock.Activate();
        Assert(writes == before && rate == 2000, "clock read failure causes no write");
        using (var clock = new GameClockRate(() => rate, value =>
        {
            Set(value);
            if (value == 8000) throw new Exception("partial write");
        }, messages.Add))
        {
            clock.Activate();
            Assert(rate == 2000 && messages.Exists(m => m.Contains("partial write")), "clock rolls back partial setter failure");
        }
        using (var clock = new GameClockRate(() => rate, value => rate = value == 8000 ? 7999 : value, messages.Add))
        {
            clock.Activate();
            Assert(rate == 2000, "clock rolls back mismatched readback");
        }
        using (var clock = new GameClockRate(() => rate == 8000 ? throw new Exception("readback") : rate,
            Set, messages.Add))
        {
            clock.Activate();
            Assert(rate == 2000, "clock restores after a failed verification read");
        }
        var blocked = new GameClockRate(() => rate, value =>
        {
            if (value == 2000) throw new Exception("blocked restore");
            Set(value);
        }, messages.Add);
        blocked.Activate();
        blocked.Dispose();
        Assert(rate == 8000 && messages.Exists(m => m.Contains("blocked restore")), "clock reports unavailable restore without throwing");
        using (var clock = Create())
        {
            clock.Activate();
            Assert(rate == 8000, "reload after failed cleanup does not rescale the rate");
        }
        Assert(rate == 2000, "replacement clock recovers original rate");
    }
}
