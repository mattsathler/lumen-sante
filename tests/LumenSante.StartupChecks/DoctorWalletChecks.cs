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
        WalletReadSnapshot opening = store.ReadSnapshot(bia);
        Assert(opening.Available && opening.Balance == 1500 && opening.Entries.Count == 2 &&
            opening.Entries[0].Sequence == 2 && opening.Entries[0].Amount == 500 &&
            opening.Entries[1].Origin == "account-opening" && opening.Entries[1].Amount == 1000,
            "wallet ledger stores opening and gameplay transactions in descending sequence order");
        Assert(ReferenceEquals(opening, store.ReadSnapshot(bia)), "wallet snapshot is cached between commits");

        const string diagnosticCommand = "wallet-check-debit-once";
        bool committedDebit = store.TryDebit(bia, 125, "Débito de teste", "fixture", diagnosticCommand);
        bool duplicateDebit = store.TryDebit(bia, 125, "Débito de teste", "fixture", diagnosticCommand);
        bool divergentRetryRejected = !store.TryDebit(bia, 126, "Débito de teste", "fixture", diagnosticCommand) &&
            !store.TryCredit(ana, 125, "Débito de teste", "fixture", diagnosticCommand);
        WalletReadSnapshot afterDebit = store.ReadSnapshot(bia);
        Assert(committedDebit && duplicateDebit && divergentRetryRejected && afterDebit.Balance == 1375 &&
            afterDebit.Entries.Count == 3 && afterDebit.Entries[0].Sequence == 3 &&
            afterDebit.Entries[0].Amount == -125 && afterDebit.Entries[0].Description == "Débito de teste" &&
            !ReferenceEquals(opening, afterDebit),
            "wallet fixture verifies one durable idempotent debit and exposes the newest entry");

        string migrationId = Guid.NewGuid().ToString("N");
        string migrationDirectory = Path.Combine(root, "wallet-migration"); Directory.CreateDirectory(migrationDirectory);
        string migrationPath = Path.Combine(migrationDirectory, "doctor-wallets.json");
        File.WriteAllText(migrationPath, "{\"Version\":1,\"Balances\":{\"" + migrationId + "\":275}}");
        var migratedStore = new DoctorWalletStore(migrationDirectory, _ => { });
        WalletReadSnapshot migrated = migratedStore.ReadSnapshot(migrationId);
        var reopenedMigration = new DoctorWalletStore(migrationDirectory, _ => { }).ReadSnapshot(migrationId);
        Assert(migrated.Available && migrated.Balance == 275 && migrated.Entries.Count == 1 &&
            migrated.Entries[0].Amount == 275 && migrated.Entries[0].Origin == "migration" &&
            migrated.Entries[0].Description == "Saldo migrado" && reopenedMigration.Entries.Count == 1,
            "wallet v1 migration preserves balance and records exactly one explicit migration entry");

        string failedDirectory = Path.Combine(root, "failed-wallet-commit"); Directory.CreateDirectory(failedDirectory);
        Directory.CreateDirectory(Path.Combine(failedDirectory, "doctor-wallets.json.tmp"));
        var failedStore = new DoctorWalletStore(failedDirectory, _ => { });
        string failedId = Guid.NewGuid().ToString("N");
        Assert(!failedStore.Ensure(failedId) && !failedStore.TryGet(failedId, out _) &&
            !failedStore.ReadSnapshot(failedId).Available && !File.Exists(Path.Combine(failedDirectory, "doctor-wallets.json")),
            "controlled wallet write failure does not publish a balance or opening entry");

        Assert(store.Delete(ana) && !new DoctorWalletStore(directory, _ => { }).TryGet(ana, out _) &&
            store.TryGet(bia, out other) && other == 1375,
            "deletion removes only the selected doctor's wallet");
        Assert(!store.Ensure("bad") && !store.TryDebit(bia, -1) && !store.TryCredit(bia, int.MaxValue),
            "wallet rejects invalid IDs, negative debits and overflow");

        string path = Path.Combine(directory, "doctor-wallets.json");
        File.WriteAllText(path, "{broken");
        var recovered = new DoctorWalletStore(directory, _ => { });
        Assert(recovered.Writable && recovered.TryGet(bia, out other) && other == 1375 &&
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
