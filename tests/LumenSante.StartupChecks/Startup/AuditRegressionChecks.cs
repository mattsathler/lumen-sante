using System;
using System.IO;
using LumenSante;
using LumenSante.Persistence;
using LumenSante.Startup;
using LumenSante.Runtime;

internal static partial class Program
{
    private static void RuntimeEnvironmentChecks()
    {
        var enhanced = RuntimeEnvironmentInfo.Create("E:\\GTA Enhanced\\GTA5.exe", "1.0.1158.16",
            new Version(3, 9, 0, 0), new Version(3, 9, 0, 6), new Version(1, 0, 0, 0));
        Assert(enhanced.Edition == "Enhanced" && enhanced.CanInitialize,
            "Enhanced build line and minimum SHVDNE runtime/API are recognized");

        var legacy = RuntimeEnvironmentInfo.Create("E:\\GTA Legacy\\GTA5.exe", "1.0.3889.0",
            new Version(3, 9, 0, 0), new Version(3, 9, 0, 6), new Version(1, 0, 0, 0));
        Assert(legacy.Edition == "Legacy" && legacy.CanInitialize,
            "Legacy build line is recognized with the shared minimum runtime/API");

        var oldHost = RuntimeEnvironmentInfo.Create("E:\\GTA Legacy\\GTA5.exe", "1.0.3889.0",
            new Version(3, 7, 0, 189), new Version(3, 6, 0, 0), new Version(1, 0, 0, 0));
        Assert(!oldHost.CanInitialize && oldHost.Describe().Contains("RuntimeMinimumMet=False"),
            "original SHVDN host is explicitly rejected before native startup");

        var vulnerableRuntime = RuntimeEnvironmentInfo.Create("E:\\GTA Legacy\\GTA5.exe", "1.0.3889.0",
            new Version(3, 9, 0, 0), new Version(3, 9, 0, 3), new Version(1, 0, 0, 0));
        Assert(!vulnerableRuntime.CanInitialize,
            "SHVDNE runtime before the Legacy blip-crash fix is rejected");

        var missingRuntime = RuntimeEnvironmentInfo.Create("E:\\GTA Legacy\\GTA5.exe", "1.0.3889.0",
            new Version(3, 9, 0, 0), new Version(0, 0), new Version(1, 0, 0, 0));
        Assert(!missingRuntime.CanInitialize,
            "missing or unreadable SHVDNE ASI version is rejected before native startup");

        var unknown = RuntimeEnvironmentInfo.Create("E:\\Custom\\GTA5.exe", "1.0.9999.0",
            new Version(3, 9, 0, 0), new Version(3, 9, 0, 6), new Version(1, 0, 0, 0));
        Assert(unknown.Edition == "Unknown", "unknown game build is never mislabeled as a supported edition");
    }

    private static void AuditRegressions()
    {
        string future = Path.Combine(root, "future-backup"); Directory.CreateDirectory(future);
        string path = Path.Combine(future, "character-session.json");
        const string newer = "{\"Version\":3,\"Positions\":{}}";
        File.WriteAllText(path, newer);
        File.WriteAllText(path + ".bak", "{\"Version\":1,\"LastCharacterId\":\"A\",\"Positions\":{}}");
        var futureStore = Store("future-backup");
        Assert(!futureStore.SelectCharacter("B", Location(20)) && File.ReadAllText(path) == newer,
            "future primary never downgraded by older backup");

        string missing = Path.Combine(root, "missing-schema"); Directory.CreateDirectory(missing);
        File.WriteAllText(Path.Combine(missing, "character-session.json"), "{}");
        Assert(!Store("missing-schema").SelectCharacter("A", Location(20)), "JSON without schema cannot overwrite saved session");

        string incomplete = Path.Combine(root, "incomplete-location"); Directory.CreateDirectory(incomplete);
        File.WriteAllText(Path.Combine(incomplete, "character-session.json"),
            "{\"Version\":1,\"LastCharacterId\":\"A\",\"Positions\":{\"A\":{\"X\":15}}}");
        Assert(Store("incomplete-location").GetLastPosition("A") == null,
            "partial position is rejected instead of defaulting missing coordinates to zero");

        var store = Store("external-ped"); store.SelectCharacter("A", Location(80));
        var world = new FakeWorld();
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); flow.Update(1600);
            world.PlayerHandle = 99; world.Position = Location(500);
            flow.Update(1700);
            Assert(world.Position.X == 500 && world.Cleanups == 1,
                "external player replacement is not teleported by recovery");
        }
        world = new FakeWorld();
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); flow.Update(1600);
            world.Interrupted = true; world.Position = Location(600);
            flow.Update(1700);
            Assert(world.Position.X == 600 && world.Cleanups == 1,
                "mission or cutscene interruption is not teleported by recovery");
        }
        world = new FakeWorld { CleanupFailures = 2, AtAltitude = false };
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); flow.Update(22000); flow.Update(23000); flow.Update(24000);
            Assert(world.Cleanups == 3 && !world.Switching,
                "transient cleanup failure is retried until resources release");
        }
        world = new FakeWorld { CleanupFailures = 20, AtAltitude = false };
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); flow.Update(22000);
            for (long time = 23000; time < 40000; time += 1000) flow.Update(time);
            Assert(world.Cleanups == 4, "permanent native cleanup failure has bounded automatic retries");
        }
        world = new FakeWorld { CleanupFailures = 1 };
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); flow.Update(1600); flow.Update(1700);
            world.Position = Location(150); flow.Update(1800);
            Assert(Store("external-ped").GetLastPosition("A").X == 80,
                "failed arrival cleanup cannot commit a new last position");
        }
        var creator = new FakeProvider { Result = CharacterCreationStatus.Cancelled, CloseFailures = 1 };
        world = new FakeWorld();
        using (var flow = new StartupFlow(world, Store("failed-editor-close"), () => creator, _ => { }))
        {
            Start(flow); flow.Update(1600); flow.Update(1700); flow.Update(1800); flow.Update(3000);
            Assert(creator.Closed == 2 && world.Visible,
                "failed creator close is retried without preventing native cleanup");
        }
        world = new FakeWorld { AtAltitude = false };
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }))
        {
            Start(flow); world.Paused = true;
            flow.Update(1501); flow.Update(60000);
            world.Paused = false; flow.Update(60001);
            Assert(flow.State == StartupFlow.Phase.Ascending && world.Cleanups == 0,
                "pause time does not consume native transition timeout");
        }
    }
}
