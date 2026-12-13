using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using LumenSante;
using LumenSante.Characters;
using LumenSante.Persistence;

namespace LumenSante.Runtime
{
    internal interface IDoctorVehicleRuntime
    {
        bool OwnershipReady { get; }
        bool TryFindOwned(DoctorVehicleRecord record, out bool destroyed, out bool occupied, out bool scanComplete);
        bool TryCapture(DoctorVehicleRecord record, out DoctorVehicleRecord snapshot);
        bool TryFindInitialSpot(CharacterLocation near, out CharacterLocation location, out string error);
        bool TryFindRecoverySpot(out CharacterLocation location, out string error);
        bool IsNear(CharacterLocation point, CharacterLocation reference, float distance);
        bool TrySpawn(DoctorVehicleRecord record, CharacterLocation location, bool repair, out DoctorVehicleRecord snapshot, out string error);
        bool TryDeleteOwned(DoctorVehicleRecord record, out bool occupied, out string error);
        bool EnsureBlip(DoctorVehicleRecord record, bool entityLoaded, string label);
        void ClearBlip();
        void UpdateRecoveryStreaming();
        void CancelRecoveryStreaming();
        int CurrentPlayerVehicleToken();
        object CaptureDiagnostics(DoctorVehicleRecord record, string label);
    }

    internal sealed class DoctorVehicleCoordinator : IDisposable
    {
        private readonly DoctorVehicleStore store;
        private readonly IDoctorVehicleRuntime runtime;
        private readonly Action<string> log;
        private readonly Action<string> notify;
        private string activeOwner;
        private string notifiedOwner;
        private DateTime nextSpawnAttempt;
        private DateTime nextCheckpoint;
        private DateTime lastRestoreAttempt;
        private int spawnAttempts;
        private bool spawnFailureNotified;
        private string pendingRecoveryOwner;
        private DateTime nextRecoveryNotice;
        private int lastPlayerVehicleToken;
        private int restoreAttempts;
        private bool disposed;
        private DateTime nextUpdateErrorLog;
        internal Func<string, bool> ProfileExists { get; set; }

        internal DoctorVehicleCoordinator(DoctorVehicleStore store, IDoctorVehicleRuntime runtime,
            Action<string> log, Action<string> notify)
        { this.store = store; this.runtime = runtime; this.log = log; this.notify = notify; }

        internal string Error => store.Error;

        private string activeLabel;

        internal void Update(string ownerId, string ownerName, CharacterLocation playerLocation)
        {
            if (disposed) return;
            try { UpdateCore(ownerId, ownerName, playerLocation); }
            catch (Exception error)
            {
                if (DateTime.UtcNow >= nextUpdateErrorLog)
                {
                    nextUpdateErrorLog = DateTime.UtcNow.AddSeconds(5);
                    log("Vehicle coordination tick failed without aborting the plugin: " + error);
                }
            }
        }

        private void UpdateCore(string ownerId, string ownerName, CharacterLocation playerLocation)
        {
            runtime.UpdateRecoveryStreaming();
            CleanupRetired();
            if (!ValidId(ownerId) || playerLocation == null || !playerLocation.IsValid)
            {
                if (pendingRecoveryOwner != null) { pendingRecoveryOwner = null; runtime.CancelRecoveryStreaming(); }
                Deactivate();
                return;
            }
            if (pendingRecoveryOwner != null) ProcessRecovery();

            if (activeOwner != ownerId)
            {
                CheckpointActive();
                runtime.ClearBlip();
                activeOwner = ownerId;
                activeLabel = ownerName;
                notifiedOwner = null;
                spawnAttempts = 0;
                spawnFailureNotified = false;
                nextSpawnAttempt = DateTime.MinValue;
                nextCheckpoint = DateTime.MinValue;
                lastRestoreAttempt = DateTime.MinValue;
                lastPlayerVehicleToken = runtime.CurrentPlayerVehicleToken();
                restoreAttempts = 0;
            }

            var record = store.FindByOwner(ownerId);
            if (record == null)
            {
                if (!store.TryReserveInitial(ownerId, NewToken(), out record))
                {
                    NotifyOnce(ownerId, "Não foi possível registrar o Blista. Consulte characters.log.");
                    return;
                }
                log("Reserved initial Blista " + record.Id + " for doctor " + ownerId + ".");
            }

            if (!runtime.OwnershipReady)
            {
                NotifyOnce(ownerId, "O Blista foi reservado, mas o jogo não liberou a identificação segura do veículo. Consulte characters.log.");
                return;
            }

            int playerVehicleToken = runtime.CurrentPlayerVehicleToken();
            if (lastPlayerVehicleToken != 0 && playerVehicleToken != lastPlayerVehicleToken)
            {
                var departed = store.FindByToken(lastPlayerVehicleToken);
                if (departed != null && departed.OwnerId == ownerId) CheckpointRecord(departed);
            }
            lastPlayerVehicleToken = playerVehicleToken;

            bool exists = runtime.TryFindOwned(record, out bool destroyed, out bool occupied, out bool scanComplete);
            if (!scanComplete) return;
            if (exists)
            {
                if (destroyed && record.State != DoctorVehicleStates.Retired && record.State != DoctorVehicleStates.Destroyed)
                {
                    if (runtime.TryCapture(record, out var snapshot))
                    {
                        snapshot.State = DoctorVehicleStates.Destroyed;
                        if (store.Save(snapshot)) record = snapshot;
                        else log("Could not persist destroyed Blista " + record.Id + ": " + store.Error);
                    }
                }
                else if (record.State == DoctorVehicleStates.Retired)
                {
                    runtime.ClearBlip();
                    if (!occupied && runtime.TryDeleteOwned(record, out occupied, out string deleteError))
                        store.RemoveRetired(record.Id);
                    return;
                }
                else if (record.State == DoctorVehicleStates.Reserved || record.State == DoctorVehicleStates.Available)
                {
                    if (DateTime.UtcNow >= nextCheckpoint)
                    {
                        if (runtime.TryCapture(record, out var snapshot))
                        {
                            snapshot.State = DoctorVehicleStates.Available;
                            if (store.Save(snapshot)) { record = snapshot; nextCheckpoint = DateTime.UtcNow.AddSeconds(5); }
                            else log("Vehicle checkpoint failed for " + record.Id + ": " + store.Error);
                        }
                    }
                }
                bool blipReady = runtime.EnsureBlip(record, true, "Blista de " + SafeLabel(activeLabel, ownerId));
                if (!blipReady) log("Owned Blista entity found but its blip could not be registered: " + record.Id);
                return;
            }

            if (record.State == DoctorVehicleStates.Retired)
            {
                runtime.ClearBlip();
                store.RemoveRetired(record.Id);
                return;
            }

            if (record.State == DoctorVehicleStates.Reserved)
            {
                if (spawnAttempts < 15 && DateTime.UtcNow >= nextSpawnAttempt)
                {
                    nextSpawnAttempt = DateTime.UtcNow.AddSeconds(2);
                    spawnAttempts++;
                    string reason = null;
                    if (runtime.TryFindInitialSpot(playerLocation, out var location, out reason) &&
                        runtime.TrySpawn(record, location, false, out var initial, out reason))
                    {
                        initial.State = DoctorVehicleStates.Available;
                        runtime.EnsureBlip(initial, true, "Blista de " + SafeLabel(activeLabel, ownerId));
                        if (store.Save(initial))
                        {
                            record = initial;
                            spawnAttempts = 0; spawnFailureNotified = false;
                            log("Materialized initial Blista " + record.Id + " at " + Format(location) + ".");
                            nextCheckpoint = DateTime.UtcNow.AddSeconds(5);
                        }
                        else log("Blista spawned but its checkpoint is pending; the ownership token will reconcile it: " + store.Error);
                        return;
                    }
                    else if (spawnAttempts >= 15 && !spawnFailureNotified)
                    {
                        spawnFailureNotified = true;
                        NotifyOnce(ownerId, "Blista reservado, mas não foi possível materializá-lo. Será possível tentar novamente pelo F6. " + reason);
                        log("Initial Blista spawn deferred after " + spawnAttempts + " attempts: " + reason);
                    }
                }
                runtime.ClearBlip();
                return;
            }

            if (record.State == DoctorVehicleStates.Available && (record.EngineHealth <= 0 || record.BodyHealth <= 0))
            {
                record.State = DoctorVehicleStates.Destroyed;
                if (store.Save(record)) notify("O Blista foi marcado como destruído. Recupere-o gratuitamente pelo F6.");
                else log("Lost snapshot could not be marked destroyed: " + store.Error);
            }

            if (record.Location != null && record.State == DoctorVehicleStates.Available &&
                runtime.IsNear(record.Location, playerLocation, 45f) && DateTime.UtcNow >= lastRestoreAttempt.AddSeconds(2))
            {
                lastRestoreAttempt = DateTime.UtcNow;
                if (runtime.TrySpawn(record, record.Location, false, out var restored, out string restoreError))
                {
                    restored.State = DoctorVehicleStates.Available;
                    if (store.Save(restored)) { record = restored; restoreAttempts = 0; }
                    else log("Restored Blista awaiting durable checkpoint: " + store.Error);
                }
                else
                {
                    restoreAttempts++;
                    log("Blista restore is waiting for a safe streamed location: " + restoreError);
                    if (restoreAttempts >= 15)
                    {
                        record.State = DoctorVehicleStates.Lost;
                        if (store.Save(record))
                        {
                            NotifyOnce(ownerId, "O Blista não pôde voltar ao último local. Use Recuperar Blista no F6.");
                            log("Unmaterialized Blista marked lost after bounded retries: " + record.Id);
                        }
                    }
                }
            }

            runtime.EnsureBlip(record, false, "Blista de " + SafeLabel(activeLabel, ownerId));
            if (record.State == DoctorVehicleStates.Destroyed || record.State == DoctorVehicleStates.Lost)
                notifiedOwner = null;
        }

        internal bool CanRecover(string ownerId)
        {
            var record = store.FindByOwner(ownerId);
            return record != null && (record.State == DoctorVehicleStates.Destroyed || record.State == DoctorVehicleStates.Lost ||
                record.State == DoctorVehicleStates.Reserved);
        }

        internal string GetActionLabel(string ownerId)
        {
            var record = store.FindByOwner(ownerId);
            return record != null && record.State == DoctorVehicleStates.Reserved
                ? "Tentar gerar Blista" : "Recuperar Blista · Grátis";
        }

        internal bool TryRecover(string ownerId, string ownerName)
        {
            var record = store.FindByOwner(ownerId);
            if (record != null && record.State == DoctorVehicleStates.Reserved)
            {
                if (!runtime.OwnershipReady)
                { notify("O jogo ainda não liberou a identificação segura do Blista. Consulte characters.log."); return false; }
                activeOwner = ownerId; activeLabel = ownerName; spawnAttempts = 0;
                spawnFailureNotified = false; nextSpawnAttempt = DateTime.MinValue;
                notify("Nova tentativa de materialização do Blista iniciada.");
                return true;
            }
            if (record == null || (record.State != DoctorVehicleStates.Destroyed && record.State != DoctorVehicleStates.Lost))
            { notify("O Blista não precisa de recuperação neste momento."); return false; }

            pendingRecoveryOwner = ownerId;
            activeLabel = ownerName;
            notify("Recuperação gratuita solicitada no ponto seguro de Pillbox Hill.");
            return ProcessRecovery();
        }

        internal bool SimulateLoss(string ownerId, string ownerName)
        {
            var record = store.FindByOwner(ownerId);
            if (record == null || record.State == DoctorVehicleStates.Reserved || record.State == DoctorVehicleStates.Retired)
            { notify("O Blista ainda não está disponível para simular perda."); return false; }
            bool exists = runtime.TryFindOwned(record, out bool destroyed, out bool occupied, out bool complete);
            if (!complete) { notify("Aguarde a verificação da entidade e tente novamente."); return false; }
            if (occupied) { notify("A simulação foi recusada porque o Blista está ocupado."); return false; }
            if (exists && runtime.TryCapture(record, out var current)) record = current;
            record.State = destroyed ? DoctorVehicleStates.Destroyed : DoctorVehicleStates.Lost;
            if (!store.Save(record)) { notify("Não foi possível persistir a simulação: " + store.Error); return false; }
            if (exists && !runtime.TryDeleteOwned(record, out occupied, out string deleteError))
                log("Simulated loss persisted but owned entity cleanup is pending: " + deleteError);
            activeLabel = ownerName;
            runtime.EnsureBlip(record, false, "Blista de " + SafeLabel(ownerName, ownerId));
            notify("Perda simulada com segurança. Abra o F6 e selecione Recuperar Blista.");
            log("Simulated recoverable vehicle loss for doctor " + ownerId + ".");
            return true;
        }

        internal object CaptureDiagnostics(string ownerId, string ownerName)
        {
            var record = store.FindByOwner(ownerId);
            if (record == null) return new Dictionary<string, object>
            {
                ["OwnerId"] = ownerId, ["RecordFound"] = false, ["StoreWritable"] = store.Writable, ["StoreError"] = store.Error
            };
            string label = "Blista de " + SafeLabel(ownerName, ownerId);
            return new Dictionary<string, object>
            {
                ["RecordFound"] = true, ["OwnerId"] = record.OwnerId, ["VehicleId"] = record.Id,
                ["OwnershipToken"] = record.OwnershipToken, ["Model"] = record.Model, ["State"] = record.State,
                ["X"] = record.Location?.X, ["Y"] = record.Location?.Y, ["Z"] = record.Location?.Z,
                ["Heading"] = record.Location?.Heading, ["Plate"] = record.Plate,
                ["EngineHealth"] = record.EngineHealth, ["BodyHealth"] = record.BodyHealth,
                ["TankHealth"] = record.TankHealth, ["CanRecover"] = CanRecover(ownerId),
                ["StoreWritable"] = store.Writable, ["StoreError"] = store.Error,
                ["Runtime"] = runtime.CaptureDiagnostics(record, label)
            };
        }

        private bool ProcessRecovery()
        {
            string ownerId = pendingRecoveryOwner;
            var record = store.FindByOwner(ownerId);
            if (record == null || (record.State != DoctorVehicleStates.Destroyed && record.State != DoctorVehicleStates.Lost))
            { pendingRecoveryOwner = null; runtime.CancelRecoveryStreaming(); return false; }
            if (!runtime.TryFindRecoverySpot(out var point, out string locationError))
            {
                if (locationError == null || !locationError.StartsWith("LOADING:", StringComparison.Ordinal))
                {
                    notify("Recuperação indisponível: " + locationError);
                    pendingRecoveryOwner = null; runtime.CancelRecoveryStreaming();
                    return false;
                }
                if (DateTime.UtcNow >= nextRecoveryNotice)
                {
                    notify(locationError.Substring("LOADING:".Length).Trim());
                    nextRecoveryNotice = DateTime.UtcNow.AddSeconds(3);
                }
                return false;
            }

            bool exists = runtime.TryFindOwned(record, out _, out bool occupied, out bool scanComplete);
            if (!scanComplete) return false;
            if (exists)
            {
                if (occupied) { notify("Recuperação adiada: o Blista está ocupado."); pendingRecoveryOwner = null; runtime.CancelRecoveryStreaming(); return false; }
                if (!runtime.TryDeleteOwned(record, out occupied, out string deleteError))
                { notify(occupied ? "Recuperação adiada: o Blista está ocupado." : "Não foi possível liberar o Blista anterior: " + deleteError); pendingRecoveryOwner = null; runtime.CancelRecoveryStreaming(); return false; }
            }

            if (!runtime.TrySpawn(record, point, true, out var recovered, out string spawnError))
            { notify("Não foi possível recuperar o Blista: " + spawnError); pendingRecoveryOwner = null; runtime.CancelRecoveryStreaming(); return false; }
            recovered.State = DoctorVehicleStates.Available;
            if (!store.Save(recovered))
            {
                // The ownership decorator makes the new entity recoverable on the next update.
                log("Recovered entity awaits durable save for " + record.Id + ": " + store.Error);
                notify("O veículo apareceu, mas o salvamento falhou. Não repita a recuperação; consulte characters.log.");
                pendingRecoveryOwner = null; runtime.CancelRecoveryStreaming();
                return false;
            }
            activeOwner = ownerId;
            spawnAttempts = 0;
            spawnFailureNotified = false;
            runtime.EnsureBlip(recovered, true, "Blista de " + SafeLabel(activeLabel, ownerId));
            pendingRecoveryOwner = null; runtime.CancelRecoveryStreaming();
            nextCheckpoint = DateTime.UtcNow.AddSeconds(5);
            notify("Blista recuperado gratuitamente no ponto seguro.");
            log("Recovered Blista " + record.Id + " for doctor " + ownerId + " at " + Format(point) + ".");
            return true;
        }

        internal bool RetireOwner(string ownerId)
        {
            var record = store.FindByOwner(ownerId);
            if (record == null) return true;
            if (!store.RetireOwner(ownerId)) { log("Could not retire vehicle records for deleted doctor " + ownerId + ": " + store.Error); return false; }
            if (activeOwner == ownerId) runtime.ClearBlip();
            // Keep the tombstone reversible until the character profile deletion commits.
            // CleanupRetired runs on subsequent updates only after CharacterProvider completes deletion.
            bool found = runtime.TryFindOwned(record, out _, out bool occupied, out _);
            if (found && occupied) log("Retired owned vehicle cleanup deferred because it is occupied: " + record.Id);
            if (activeOwner == ownerId) { activeOwner = null; lastPlayerVehicleToken = 0; }
            return true;
        }

        internal bool RestoreOwner(string ownerId)
        {
            if (!store.RestoreRetiredOwner(ownerId))
            { log("Could not roll back vehicle retirement for " + ownerId + ": " + store.Error); return false; }
            log("Vehicle ownership retirement rolled back for " + ownerId + ".");
            return true;
        }

        private void CleanupRetired()
        {
            foreach (var record in store.All())
            {
                if (record.State != DoctorVehicleStates.Retired) continue;
                if (ProfileExists != null && ProfileExists(record.OwnerId))
                {
                    if (store.RestoreRetiredOwner(record.OwnerId))
                        log("Restored vehicle tombstone because its doctor profile still exists: " + record.OwnerId + ".");
                    continue;
                }
                bool found = runtime.TryFindOwned(record, out _, out bool occupied, out bool complete);
                if (!complete) continue;
                if (found)
                {
                    if (occupied) continue;
                    if (!runtime.TryDeleteOwned(record, out occupied, out string error))
                    { log("Retired vehicle cleanup failed for " + record.Id + ": " + error); continue; }
                }
                store.RemoveRetired(record.Id);
            }
        }

        private void Deactivate()
        {
            if (activeOwner == null) { lastPlayerVehicleToken = 0; runtime.ClearBlip(); runtime.CancelRecoveryStreaming(); return; }
            CheckpointActive();
            activeOwner = null;
            lastPlayerVehicleToken = 0;
            notifiedOwner = null;
            runtime.ClearBlip();
            runtime.CancelRecoveryStreaming();
        }

        private void CheckpointActive()
        {
            if (!ValidId(activeOwner)) return;
            var record = store.FindByOwner(activeOwner);
            if (record == null || record.State == DoctorVehicleStates.Retired) return;
            CheckpointRecord(record);
        }

        private void CheckpointRecord(DoctorVehicleRecord record)
        {
            if (runtime.TryFindOwned(record, out bool destroyed, out _, out bool complete) && complete &&
                runtime.TryCapture(record, out var snapshot))
            {
                snapshot.State = destroyed ? DoctorVehicleStates.Destroyed : DoctorVehicleStates.Available;
                if (!store.Save(snapshot)) log("Final vehicle checkpoint failed for " + record.Id + ": " + store.Error);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            CheckpointActive();
            runtime.ClearBlip();
            runtime.CancelRecoveryStreaming();
            pendingRecoveryOwner = null;
            disposed = true;
        }

        private void NotifyOnce(string ownerId, string message)
        { if (notifiedOwner == ownerId) return; notifiedOwner = ownerId; notify(message); }
        private static string SafeLabel(string name, string id)
        {
            string value = string.IsNullOrWhiteSpace(name) ? (id.Length > 6 ? id.Substring(0, 6) : id) : name.Trim();
            value = value.Replace("~", "").Replace("\r", " ").Replace("\n", " ");
            return value.Length > 28 ? value.Substring(0, 28) : value;
        }
        private static string Format(CharacterLocation location) => location.X.ToString("0.0") + "," + location.Y.ToString("0.0") + "," + location.Z.ToString("0.0");
        private static bool ValidId(string id) => Guid.TryParse(id, out var parsed) && id == parsed.ToString("N");
        private static int NewToken()
        {
            var bytes = new byte[4];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            int token = BitConverter.ToInt32(bytes, 0) & int.MaxValue;
            return token == 0 ? 1 : token;
        }
    }
}
