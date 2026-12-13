using System;
using LumenSante.Runtime;

internal static partial class Program
{
    private sealed class FakeMugshotStreaming : IMugshotStreaming
    {
        internal int Interior = 17, Pins, Unpins, Starts, Stops, StopFailures;
        internal bool IsDisabled, IsCapped, IsReady, Active, Loaded, Switch;
        internal bool AcceptStart = true;
        public int FindInterior() => Interior;
        public bool Disabled(int id) => IsDisabled;
        public bool Capped(int id) => IsCapped;
        public void Disable(int id, bool value) { IsDisabled = value; }
        public void Cap(int id, bool value) { IsCapped = value; }
        public void Pin(int id) { Pins++; }
        public void Unpin(int id) { Unpins++; }
        public void Refresh(int id) { }
        public bool Ready(int id) => IsReady;
        public bool SceneActive => Active;
        public bool Switching => Switch;
        public bool SceneLoaded => Loaded;
        public bool StartScene() { Starts++; if (AcceptStart) Active = true; return AcceptStart; }
        public void StopScene()
        {
            Stops++;
            if (StopFailures-- > 0) throw new Exception("stop failed");
            Active = false;
        }
    }

    private static void MugshotStreaming()
    {
        var native = new FakeMugshotStreaming { IsDisabled = true, IsCapped = true };
        using (var room = new MugshotInterior(native, _ => { }))
        {
            Assert(!room.Update() && !native.IsDisabled && !native.IsCapped && native.Pins == 1 && native.Starts == 1,
                "mugshot explicitly enables uncaps pins and starts remote scene before waiting for readiness");
            native.IsReady = true;
            Assert(!room.Update() && native.Starts == 1 && native.Stops == 0,
                "ready interior alone cannot bypass remote scene streaming");
            native.Loaded = true;
            Assert(room.Update() && native.Stops == 1 && !native.Active,
                "loaded mugshot stops only its own streaming scene before preview");
            room.Update();
            Assert(native.Starts == 1 && native.Pins == 1, "prepared interior is retained across preview model changes");
        }
        Assert(native.IsDisabled && native.IsCapped && native.Unpins == 1 && native.Stops == 1,
            "mugshot cleanup restores original disabled and capped flags without stopping scene twice");

        native = new FakeMugshotStreaming { Active = true };
        using (var room = new MugshotInterior(native, _ => { }))
            Assert(!room.Update() && native.Starts == 0, "foreign scene prevents overlapping editor streaming");
        Assert(native.Stops == 0 && native.Active && !native.IsDisabled && !native.IsCapped,
            "editor cleanup preserves foreign scene and originally enabled interior");

        native = new FakeMugshotStreaming { Interior = 0 };
        using (var room = new MugshotInterior(native, _ => { }))
            Assert(!room.Update() && native.Pins == 0 && native.Starts == 0, "missing mugshot never pins an invalid interior");

        native = new FakeMugshotStreaming { Switch = true };
        using (var room = new MugshotInterior(native, _ => { }))
            Assert(!room.Update() && native.Starts == 0, "native character switch defers new load scene");

        native = new FakeMugshotStreaming { IsDisabled = true, IsCapped = true };
        var failed = new MugshotInterior(native, _ => { });
        failed.Update(); native.StopFailures = 1;
        try { failed.Dispose(); } catch (AggregateException) { }
        Assert(native.Unpins == 1 && native.IsDisabled && native.IsCapped,
            "streaming stop failure does not prevent unpinning or restoring interior flags");
        failed.Dispose();
        Assert(native.Stops == 2 && native.Unpins == 1, "failed owned scene cleanup can retry without duplicate interior cleanup");

        native = new FakeMugshotStreaming { AcceptStart = false };
        using (var room = new MugshotInterior(native, _ => { }))
            Assert(!room.Update(), "rejected load scene start stays pending");
        Assert(native.Stops == 0, "rejected scene start grants no ownership for cleanup");
    }
}
