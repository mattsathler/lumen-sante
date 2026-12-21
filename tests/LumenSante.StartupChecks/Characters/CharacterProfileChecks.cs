using System;
using System.IO;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using LumenSante;
using LumenSante.Characters;
using LumenSante.Persistence;
using LumenSante.Startup;

internal static partial class Program
{
    private static void CharacterProfiles()
    {
        string directory = Path.Combine(root, "character-profiles");
        var store = new CharacterProfileStore(directory, _ => { });
        var a = CharacterProfile.Create(Location(10)); a.Name = "Ana";
        var b = CharacterProfile.Create(Location(50)); b.Name = "Bruno";
        Assert(store.All().Length == 0 && store.Writable, "absent character file starts with empty writable collection");
        Assert(store.Save(a) && store.Save(b) && a.Id != b.Id, "multiple doctors have persistent unique IDs");
        a.Name = "Unsaved";
        var copy = store.Find(b.Id); copy.Appearance.Features[0] = .8f;
        Assert(store.Find(a.Id).Name == "Ana" && store.Find(b.Id).Appearance.Features[0] == 0, "draft mutations cannot alter stored profiles");
        a = store.Find(a.Id); a.Name = "Ana Maria"; a.Appearance.Features[0] = .3f;
        Assert(store.Save(a) && store.All().Length == 2, "editing preserves ID without duplicate profile");
        var reload = new CharacterProfileStore(directory, _ => { });
        Assert(reload.Find(a.Id).Name == "Ana Maria" && reload.Find(a.Id).Appearance.Features[0] == .3f &&
            reload.Find(b.Id).Spawn.X == 50,
            "appearance and spawn survive restart independently per doctor");
        var invalid = reload.Find(a.Id); invalid.Name = "~r~bad";
        Assert(!reload.Save(invalid) && reload.Find(a.Id).Name == "Ana Maria", "invalid display name cannot overwrite doctor");
        invalid = reload.Find(a.Id); invalid.Appearance.Features = new float[19];
        Assert(!reload.Save(invalid), "truncated face data rejected before save");
        invalid = reload.Find(a.Id); invalid.Appearance.ShapeMix = float.NaN;
        Assert(!reload.Save(invalid), "nonfinite appearance rejected");
        Assert(reload.Delete(b.Id) && new CharacterProfileStore(directory, _ => { }).Find(b.Id) == null &&
            reload.Find(a.Id) != null, "deletion persists and preserves other doctors");
        string path = Path.Combine(directory, "characters.json");
        File.WriteAllText(path, "{broken");
        var recovered = new CharacterProfileStore(directory, _ => { });
        Assert(recovered.Writable && recovered.All().Length == 2 && Directory.GetFiles(directory, "*.invalid-*").Length == 1,
            "corrupt character file recovers durable backup and preserves invalid original");
        const string future = "{\"Version\":2,\"Profiles\":[]}";
        File.WriteAllText(path, future);
        var protectedStore = new CharacterProfileStore(directory, _ => { });
        Assert(!protectedStore.Writable && !protectedStore.Save(a) && File.ReadAllText(path) == future,
            "future character schema cannot be downgraded by backup or overwritten");

        string blocked = Path.Combine(root, "blocked-character-save"); Directory.CreateDirectory(blocked);
        Directory.CreateDirectory(Path.Combine(blocked, "characters.json.tmp"));
        var failed = new CharacterProfileStore(blocked, _ => { });
        Assert(!failed.Save(a) && failed.All().Length == 0, "failed profile write leaves in-memory collection uncommitted");

        string malformed = Path.Combine(root, "malformed-character"); Directory.CreateDirectory(malformed);
        string malformedPath = Path.Combine(malformed, "characters.json");
        string serialized = new JavaScriptSerializer().Serialize(new { Version = 1, Profiles = new[] { a } });
        string legacy = Path.Combine(root, "legacy-wallet-profile"); Directory.CreateDirectory(legacy);
        string legacyPath = Path.Combine(legacy, "characters.json");
        File.WriteAllText(legacyPath, serialized.Replace("\"Name\":", "\"Cash\":125,\"Name\":"));
        var legacyStore = new CharacterProfileStore(legacy, _ => { });
        Assert(legacyStore.Writable && legacyStore.Find(a.Id)?.Name == "Ana Maria" &&
            legacyStore.Save(legacyStore.Find(a.Id)) && !File.ReadAllText(legacyPath).Contains("\"Cash\""),
            "profiles from discarded wallet prototype load and shed obsolete cash on save");
        var serializer = new JavaScriptSerializer();
        var raw = serializer.Deserialize<Dictionary<string, object>>(serializer.Serialize(a));
        raw["Spawn"] = new Dictionary<string, object>();
        File.WriteAllText(malformedPath, serializer.Serialize(new { Version = 1, Profiles = new[] { raw } }));
        Assert(!new CharacterProfileStore(malformed, _ => { }).Writable, "missing spawn coordinates cannot become a valid zero position");
        File.WriteAllText(malformedPath, new JavaScriptSerializer().Serialize(new { Version = 1, Profiles = new[] { a, a } }));
        Assert(!new CharacterProfileStore(malformed, _ => { }).Writable, "duplicate persisted doctor IDs rejected");
        File.WriteAllText(malformedPath, serialized.Replace("\"Female\":false,", ""));
        Assert(!new CharacterProfileStore(malformed, _ => { }).Writable, "incomplete appearance schema rejected rather than silently defaulted");
    }

    private sealed class PreparingProvider : ICharacterProvider, ICharacterPreparation
    {
        internal bool Ready;
        internal int Restores;
        private readonly FakeProvider inner = new FakeProvider();
        public bool PrepareForRestore(string id) => Ready;
        public bool Contains(string id) => inner.Contains(id);
        public bool Restore(string id) { Restores++; return inner.Restore(id); }
        public bool IsCurrent(string id) => inner.IsCurrent(id);
        public CharacterLocation GetSafeLocation(string id) => inner.GetSafeLocation(id);
        public void BeginCreation() => inner.BeginCreation();
        public CharacterCreationStatus PollCreation(out string id) => inner.PollCreation(out id);
        public void CloseCreation() => inner.CloseCreation();
    }
    private static void CharacterPreparation()
    {
        var store = Store("preparation"); store.SelectCharacter("A", Location(80));
        var world = new FakeWorld(); var provider = new PreparingProvider();
        using (var flow = new StartupFlow(world, store, () => provider, _ => { }, "A", true))
        {
            flow.Update(0); flow.Update(100);
            Assert(world.SkyReturns == 1 && provider.Restores == 0 && world.Descents == 0,
                "editor sky view is prepared once while model loading defers descent");
            provider.Ready = true; flow.Update(200); flow.Update(300); flow.Update(400);
            Assert(flow.State == StartupFlow.Phase.Finished && provider.Restores == 1 && world.Descents == 1 && world.Cleanups == 1,
                "prepared editor appearance descends once and releases return resources");
        }
        world = new FakeWorld(); provider = new PreparingProvider();
        var cancelledReturn = new StartupFlow(world, store, () => provider, _ => { }, "A", true);
        cancelledReturn.Update(0); cancelledReturn.Dispose(); cancelledReturn.Dispose();
        Assert(world.SkyReturns == 1 && world.Cleanups == 1 && world.Descents == 0,
            "reload during editor model preparation releases sky resources exactly once");
        world = new FakeWorld(); provider = new PreparingProvider();
        using (var flow = new StartupFlow(world, store, () => provider, _ => { }))
        {
            Start(flow); flow.Update(1600); flow.Update(5000);
            Assert(flow.State == StartupFlow.Phase.Preparing && provider.Restores == 0 && world.Position.X == 0,
                "asynchronous model loading defers restore and teleport without resetting deadline");
            provider.Ready = true; flow.Update(5100); flow.Update(5200); flow.Update(5300);
            Assert(flow.State == StartupFlow.Phase.Finished && provider.Restores == 1 && world.Position.X == 80,
                "prepared character resumes native arrival exactly once");
        }
        world = new FakeWorld(); provider = new PreparingProvider();
        using (var flow = new StartupFlow(world, store, () => provider, _ => { }))
        {
            Start(flow); flow.Update(1600); flow.Update(17000);
            Assert(flow.State == StartupFlow.Phase.Finished && world.Cleanups == 1 && provider.Restores == 0,
                "unavailable character model times out and releases transition");
        }
        store.SelectCharacter("B", Location(50)); store.SelectCharacter("A", Location(80));
        Assert(store.ForgetCharacter("B") && store.LastCharacterId == "A" && store.GetLastPosition("B") == null,
            "deleting another doctor removes only its session position");
        Assert(store.ForgetCharacter("A") && Store("preparation").LastCharacterId == null && store.GetLastPosition("A") == null,
            "deleting selected doctor durably clears selection and its position");
        store.SelectCharacter("B", Location(50)); store.SelectCharacter("A", Location(80));
        world = new FakeWorld();
        using (var flow = new StartupFlow(world, store, () => new FakeProvider(), _ => { }, "B"))
        {
            Start(flow); flow.Update(1600); flow.Update(1700); flow.Update(1800);
            Assert(store.LastCharacterId == "B" && world.Position.X == 50 && store.GetLastPosition("A").X == 80,
                "explicit doctor selection overrides previous doctor and preserves independent destinations");
        }
    }
}
