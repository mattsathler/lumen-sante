using System;
using System.IO;
using LumenSante.Startup;

internal static partial class Program
{
    private static void SessionClockChecks()
    {
        const string folder = "session-clock";
        Directory.CreateDirectory(Path.Combine(root, folder));
        var file = Path.Combine(root, folder, "character-session.json");
        string v1 = "{\"Version\":1,\"LastCharacterId\":\"A\",\"Positions\":{\"A\":{\"X\":10,\"Y\":20,\"Z\":30,\"Heading\":40}}}";
        File.WriteAllText(file, v1);
        var store = Store(folder);
        var provider = new FakeProvider();
        var first = new DateTime(2013, 12, 24, 14, 48, 45);
        var world = new FakeWorld { GameTime = first };
        Assert(store.GetGameTime("A") == null && File.ReadAllText(file) == v1, "v1 session load does not invent a game date or rewrite the save");
        using (var flow = new StartupFlow(world, store, () => provider, _ => { }))
        {
            Start(flow);
            flow.Update(1600); flow.Update(1700); flow.Update(1800);
            Assert(flow.SessionReady && store.GetGameTime("A") == first && world.Position.X == 10 &&
                File.ReadAllText(file + ".bak") == v1, "v1 first arrival keeps GTA time and upgrades position and clock atomically");
            world.Ready = false;
            world.GameTime = first.AddHours(1);
            world.Position = Location(410);
            flow.Update(7000);
            Assert(Store(folder).GetGameTime("A") == world.GameTime && store.GetLastPosition("A").X == 10,
                "Driving updates game time without replacing the last safe position");
            world.Ready = true;
            world.Position = Location(42);
            world.GameTime = first.AddDays(1);
            flow.Update(12500);
            Assert(Store(folder).GetGameTime("A") == world.GameTime && store.GetLastPosition("A").X == 42,
                "Periodic save persists day and position together");
            world.GameTime = first.AddDays(2);
        }
        var a = first.AddDays(2);
        var b = new DateTime(2016, 2, 29, 1, 0, 0);
        Assert(Store(folder).GetGameTime("A") == a, "Unload captures latest active doctor time");
        Assert(store.SavePosition("B", Location(70), b) && !store.SavePosition("B", Location(71), DateTime.UtcNow) &&
            store.GetLastPosition("B").X == 70, "Only game-local timestamps can be saved");
        store = Store(folder);
        world = new FakeWorld { GameTime = new DateTime(2013, 12, 31, 23, 0, 0) };
        using (var flow = new StartupFlow(world, store, () => provider, _ => { }, "B"))
        {
            Start(flow);
            flow.Update(1600); flow.Update(1700);
            Assert(flow.State == StartupFlow.Phase.Timelapse && !flow.SessionReady &&
                store.LastCharacterId == "A" && world.Descents == 0, "Doctor switch keeps gameplay inactive during sky timelapse");
            flow.Update(3200);
            Assert(world.GameTime == b.Date && world.Position.X == 70, "Forward timelapse crosses midnight onto February 29");
            world.Paused = true;
            flow.Update(6200);
            world.Paused = false;
            flow.Update(6200);
            Assert(flow.State == StartupFlow.Phase.Timelapse && world.GameTime == b.Date, "Pause suspends clock transition");
            flow.Update(7700);
            Assert(world.Descents == 1 && world.GameTime == b && !flow.SessionReady, "Clock reaches destination before descent");
            world.GameTime = first;
            flow.Update(7800);
            Assert(flow.SessionReady && world.GameTime == b && store.LastCharacterId == "B" &&
                store.GetGameTime("A") == a && store.GetGameTime("B") == b, "Arrival corrects native clock changes before releasing the session");
        }

        var newYear = new DateTime(2014, 1, 1, 0, 30, 0);
        store.SavePosition("B", Location(70), newYear);
        var origin = new DateTime(2020, 5, 6, 23, 30, 0);
        world = new FakeWorld { GameTime = origin };
        using (var flow = new StartupFlow(world, Store(folder), () => provider, _ => { }))
        {
            Start(flow);
            flow.Update(1600); flow.Update(1700); flow.Update(3200);
            Assert(world.GameTime == newYear.Date, "Reload restores saved year across the December boundary");
        }
        Assert(world.GameTime == origin && Store(folder).GetGameTime("B") == newYear &&
            world.Position.X == 0, "Aborted timelapse restores world and never saves a partial clock");
        world = new FakeWorld { GameTime = origin };
        using (var flow = new StartupFlow(world, Store(folder), () => provider, _ => { }))
        {
            Start(flow);
            flow.Update(1600); flow.Update(1700); flow.Update(4700); flow.Update(4800);
            Assert(flow.SessionReady && world.GameTime == newYear, "Startup restores full saved date even if host date differs");
        }
        world = new FakeWorld { GameTime = origin };
        using (var flow = new StartupFlow(world, Store(folder), () => provider, _ => { }, "A"))
        {
            Start(flow);
            flow.Update(1600); flow.Update(1700); flow.Update(2700);
            world.IgnoreClockWrites = true;
            flow.Update(4700); flow.Update(4800);
            Assert(!flow.SessionReady && world.Notices == 1 && Store(folder).GetGameTime("A") == a &&
                Store(folder).LastCharacterId == "B", "Failed clock readback cannot commit incoming doctor or overwrite saved time");
        }
        var next = Store(folder);
        Assert(next.ForgetCharacter("B") && Store(folder).GetGameTime("B") == null && Store(folder).GetGameTime("A") == a,
            "Deleting a profile removes only that doctor's clock");
        var valid = File.ReadAllText(file);
        File.WriteAllText(file, valid.Replace(a.Ticks.ToString(), "-1"));
        Assert(Store(folder).GetGameTime("A") == a && File.ReadAllText(file).Contains(a.Ticks.ToString()),
            "Invalid game time recovers from the last durable session");
    }
}
