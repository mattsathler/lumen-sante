using System;
using System.IO;
using LumenSante;
using LumenSante.Persistence;
using LumenSante.Startup;

internal static partial class Program
{
    private static void Persistence()
    {
        var store = Store("profiles");
        Assert(store.SelectCharacter("A", Location(10)), "select A");
        Assert(store.SelectCharacter("B", Location(50)), "select B");
        var reload = Store("profiles");
        Assert(reload.LastCharacterId == "B" && reload.GetLastPosition("A").X == 10 && reload.GetLastPosition("B").X == 50,
            "selection and positions isolated after restart");
        Assert(!reload.SavePosition("B", Location(float.NaN)), "invalid coordinates rejected");
        Assert(reload.GetLastPosition("B").X == 50, "rejection preserves previous position");
        File.WriteAllText(Path.Combine(root, "profiles", "character-session.json"), "{truncated");
        var recovered = Store("profiles");
        Assert(recovered.LastCharacterId == "A", "corrupt primary recovered from last durable backup");
        File.Delete(Path.Combine(root, "profiles", "character-session.json"));
        Assert(Store("profiles").LastCharacterId == "A", "missing primary recovered from backup");
        string future = Path.Combine(root, "future"); Directory.CreateDirectory(future);
        string path = Path.Combine(future, "character-session.json");
        const string newer = "{\"Version\":2,\"Positions\":{}}";
        File.WriteAllText(path, newer);
        Assert(!Store("future").SelectCharacter("A", Location(10)) && File.ReadAllText(path) == newer,
            "unsupported schema protected against overwrite");
        string blocked = Path.Combine(root, "blocked"); Directory.CreateDirectory(blocked);
        Directory.CreateDirectory(Path.Combine(blocked, "character-session.json.tmp"));
        var failed = Store("blocked");
        Assert(!failed.SelectCharacter("A", Location(10)) && failed.LastCharacterId == null, "write failure does not commit in-memory selection");
        string malformed = Path.Combine(root, "null-record"); Directory.CreateDirectory(malformed);
        File.WriteAllText(Path.Combine(malformed, "character-session.json"), "{\"Version\":1,\"LastCharacterId\":\"A\",\"Positions\":{\"A\":null}}");
        Assert(Store("null-record").GetLastPosition("A") == null, "null position record safely rejected");
    }
}
