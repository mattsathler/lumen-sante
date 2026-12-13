using System;
using System.IO;
using LumenSante.Persistence;

internal static partial class Program
{
    private static void DoctorWalletChecks()
    {
        string directory = Path.Combine(root, "doctor-wallets");
        var store = new DoctorWalletStore(directory, _ => { });
        string ana = Guid.NewGuid().ToString("N"), bia = Guid.NewGuid().ToString("N");
        Assert(store.Ensure(ana) && store.Ensure(bia) && store.TryGet(ana, out int start) &&
            start == 1000 && store.TryGet(bia, out int other) && other == 1000,
            "new doctors receive separate 1000 balances");
        Assert(store.TryDebit(ana, 250) && !store.TryDebit(ana, 751) &&
            store.TryGet(ana, out int balance) && balance == 750 && store.TryGet(bia, out other) && other == 1000,
            "debit is single, bounded and isolated by doctor ID");
        Assert(store.TryCredit(bia, 500) && new DoctorWalletStore(directory, _ => { }).TryGet(bia, out other) && other == 1500,
            "credit survives reload without changing another doctor");
        Assert(store.Delete(ana) && !new DoctorWalletStore(directory, _ => { }).TryGet(ana, out _) &&
            store.TryGet(bia, out other) && other == 1500,
            "deletion removes only the selected doctor's wallet");
        Assert(!store.Ensure("bad") && !store.TryDebit(bia, -1) && !store.TryCredit(bia, int.MaxValue),
            "wallet rejects invalid IDs, negative debits and overflow");

        string path = Path.Combine(directory, "doctor-wallets.json");
        File.WriteAllText(path, "{broken");
        var recovered = new DoctorWalletStore(directory, _ => { });
        Assert(recovered.Writable && recovered.TryGet(bia, out other) && other == 1500 &&
            Directory.GetFiles(directory, "*.invalid-*").Length == 1,
            "corrupt wallet recovers its last durable backup");
        const string future = "{\"Version\":2,\"Balances\":{}}";
        File.WriteAllText(path, future);
        var protectedStore = new DoctorWalletStore(directory, _ => { });
        Assert(!protectedStore.Writable && !protectedStore.TryCredit(bia, 1) && File.ReadAllText(path) == future,
            "future wallet schema is not overwritten");

        string incomplete = Path.Combine(root, "incomplete-wallet"); Directory.CreateDirectory(incomplete);
        File.WriteAllText(Path.Combine(incomplete, "doctor-wallets.json"), "{\"Version\":1}");
        Assert(!new DoctorWalletStore(incomplete, _ => { }).Writable,
            "incomplete wallet document cannot reset saved balances silently");
    }
}
