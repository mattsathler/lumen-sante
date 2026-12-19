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
        bool TryFindRestoreSpot(CharacterLocation saved, CharacterLocation player, out CharacterLocation location, out string error);
        bool TryFindDeliverySpot(CharacterLocation near, out CharacterLocation location, out string error);
        bool IsNear(CharacterLocation point, CharacterLocation reference, float distance);
        bool TrySpawn(DoctorVehicleRecord record, CharacterLocation location, bool repair, out DoctorVehicleRecord snapshot, out string error);
        bool TryStartDelivery(DoctorVehicleRecord record, CharacterLocation target, out string error);
        bool UpdateDelivery(CharacterLocation target, out bool arrived, out string error);
        void CancelDelivery();
        string VehicleDisplayName(string modelName);
        bool TryDeleteOwned(DoctorVehicleRecord record, out bool occupied, out string error);
        bool EnsureBlip(DoctorVehicleRecord record, bool entityLoaded, string label);
        void ClearBlip();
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
        private string pendingDeliveryOwner;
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

        internal bool SetActiveVehicle(string ownerId, string vehicleId)
        {
            if (pendingDeliveryOwner == ownerId)
            { notify("Aguarde a entrega atual antes de trocar o veículo ativo."); return false; }
            var previous = store.FindByOwner(ownerId);
            if (ownerId == activeOwner && previous != null && runtime.TryFindOwned(previous, out _, out _, out bool complete) &&
                complete && runtime.TryCapture(previous, out var snapshot) && !store.Save(snapshot))
            { notify("Não foi possível salvar o veículo ativo antes da troca: " + store.Error); return false; }
            if (!store.SetActiveVehicle(ownerId, vehicleId))
            { notify("Não foi possível ativar esse veículo: " + store.Error); return false; }
            if (ownerId == activeOwner) runtime.ClearBlip();
            log("Active vehicle for doctor " + ownerId + " set to " + vehicleId + ".");
            return true;
        }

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
            CleanupRetired();
            if (!ValidId(ownerId) || playerLocation == null || !playerLocation.IsValid)
            {
                if (pendingDeliveryOwner != null) { pendingDeliveryOwner = null; runtime.CancelDelivery(); }
                Deactivate();
                return;
            }

            if (activeOwner != ownerId)
            {
                if (pendingDeliveryOwner != null && pendingDeliveryOwner != ownerId)
                { pendingDeliveryOwner = null; runtime.CancelDelivery(); }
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
                    NotifyOnce(ownerId, "Não foi possível registrar o veículo. Consulte characters.log.");
                    return;
                }
                log("Reserved initial " + VehicleName(record) + " " + record.Id + " for doctor " + ownerId + ".");
            }

            if (!runtime.OwnershipReady)
            {
                NotifyOnce(ownerId, "O veículo foi reservado, mas o jogo não liberou a identificação segura. Consulte characters.log.");
                return;
            }

            if (pendingDeliveryOwner == ownerId)
            {
                bool stillDelivering = runtime.UpdateDelivery(playerLocation, out bool arrived, out string deliveryError);
                if (!stillDelivering)
                {
                    pendingDeliveryOwner = null;
                    if (arrived) notify("Seu veículo chegou.");
                    else if (!string.IsNullOrWhiteSpace(deliveryError))
                    {
                        notify("A entrega do veículo foi interrompida: " + deliveryError);
                        log("Vehicle delivery ended for " + ownerId + ": " + deliveryError);
                    }
                }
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
                        else log("Could not persist destroyed vehicle " + record.Id + ": " + store.Error);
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
                bool blipReady = runtime.EnsureBlip(record, true, VehicleName(record) + " de " + SafeLabel(activeLabel, ownerId));
                if (!blipReady) log("Owned vehicle entity found but its blip could not be registered: " + record.Id);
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
                        runtime.EnsureBlip(initial, true, VehicleName(initial) + " de " + SafeLabel(activeLabel, ownerId));
                        if (store.Save(initial))
                        {
                            record = initial;
                            spawnAttempts = 0; spawnFailureNotified = false;
                            log("Materialized initial " + VehicleName(record) + " " + record.Id + " at " + Format(location) + ".");
                            nextCheckpoint = DateTime.UtcNow.AddSeconds(5);
                        }
                        else log("Vehicle spawned but its checkpoint is pending; the ownership token will reconcile it: " + store.Error);
                        return;
                    }
                    else if (spawnAttempts >= 15 && !spawnFailureNotified)
                    {
                        spawnFailureNotified = true;
                        NotifyOnce(ownerId, VehicleName(record) + " reservado, mas não foi possível materializá-lo. Tente novamente em F6 > Gerenciar médicos. " + reason);
                        log("Initial vehicle spawn deferred after " + spawnAttempts + " attempts: " + reason);
                    }
                }
                runtime.ClearBlip();
                return;
            }

            if (record.State == DoctorVehicleStates.Available && (record.EngineHealth <= 0 || record.BodyHealth <= 0))
            {
                record.State = DoctorVehicleStates.Destroyed;
                if (store.Save(record)) notify("O " + VehicleName(record) + " foi marcado como destruído. Recupere-o gratuitamente em F6 > Gerenciar médicos.");
                else log("Lost snapshot could not be marked destroyed: " + store.Error);
            }

            if (record.Location != null && record.State == DoctorVehicleStates.Available &&
                runtime.IsNear(record.Location, playerLocation, 175f) && DateTime.UtcNow >= lastRestoreAttempt.AddSeconds(2))
            {
                lastRestoreAttempt = DateTime.UtcNow;
                CharacterLocation restoreLocation = record.Location.Copy();
                bool usedFallback = false;
                bool restoredSuccessfully = runtime.TrySpawn(record, restoreLocation, false, out var restored, out string restoreError);
                if (!restoredSuccessfully)
                {
                    string savedPositionError = restoreError;
                    if (runtime.TryFindRestoreSpot(record.Location, playerLocation, out var fallbackLocation, out string fallbackError))
                    {
                        usedFallback = true;
                        restoreLocation = fallbackLocation;
                        restoredSuccessfully = runtime.TrySpawn(record, restoreLocation, false, out restored, out string fallbackSpawnError);
                        if (!restoredSuccessfully)
                            restoreError = "Saved position failed (" + savedPositionError + "). Fallback failed (" + fallbackSpawnError + ").";
                    }
                    else restoreError = "Saved position failed (" + savedPositionError + "). Fallback search failed (" + fallbackError + ").";
                }

                if (restoredSuccessfully)
                {
                    restored.State = DoctorVehicleStates.Available;
                    if (store.Save(restored))
                    {
                        record = restored; restoreAttempts = 0;
                        log("Restored " + VehicleName(record) + " " + record.Id +
                            (usedFallback ? " at a safe fallback near its saved location at " : " at its saved location ") +
                            Format(restoreLocation) + ".");
                    }
                    else log("Restored vehicle awaiting durable checkpoint: " + store.Error);
                }
                else
                {
                    restoreAttempts++;
                    log("Vehicle restore is waiting for a safe streamed location: " + restoreError);
                    if (restoreAttempts >= 15)
                    {
                        record.State = DoctorVehicleStates.Lost;
                        if (store.Save(record))
                        {
                            NotifyOnce(ownerId, "O " + VehicleName(record) + " não pôde voltar ao último local. Use F6 > Gerenciar médicos para tentar novamente.");
                            log("Unmaterialized vehicle marked lost after bounded retries: " + record.Id);
                        }
                    }
                }
            }

            runtime.EnsureBlip(record, false, VehicleName(record) + " de " + SafeLabel(activeLabel, ownerId));
            if (record.State == DoctorVehicleStates.Destroyed || record.State == DoctorVehicleStates.Lost)
                notifiedOwner = null;
        }

        internal bool CanRecover(string ownerId)
        {
            var record = store.FindByOwner(ownerId);
            return record != null && (record.State == DoctorVehicleStates.Destroyed || record.State == DoctorVehicleStates.Lost ||
                record.State == DoctorVehicleStates.Reserved);
        }

        internal bool CanRequestDelivery(string ownerId)
        {
            var record = store.FindByOwner(ownerId);
            return record != null && record.State == DoctorVehicleStates.Available;
        }

        internal bool RequestDelivery(string ownerId, string ownerName, CharacterLocation playerLocation)
        {
            return BeginDelivery(ownerId, ownerName, playerLocation, false);
        }

        internal string GetActionLabel(string ownerId)
        {
            var record = store.FindByOwner(ownerId);
            if (record == null) return "Trazer meu veículo";
            string vehicleName = VehicleName(record);
            if (record.State == DoctorVehicleStates.Available) return "Trazer meu " + vehicleName;
            if (record.State == DoctorVehicleStates.Reserved) return "Gerar " + vehicleName + " · Grátis";
            return "Recuperar " + vehicleName + " · Grátis";
        }

        internal bool TryRecover(string ownerId, string ownerName, CharacterLocation playerLocation)
        {
            return BeginDelivery(ownerId, ownerName, playerLocation, true);
        }

        private bool BeginDelivery(string ownerId, string ownerName, CharacterLocation playerLocation, bool recovery)
        {
            if (pendingDeliveryOwner != null)
            { notify(pendingDeliveryOwner == ownerId ? "Seu veículo já está a caminho." : "Outro veículo já está em entrega."); return false; }
            if (ownerId != activeOwner || playerLocation == null || !playerLocation.IsValid)
            { notify("Ative o médico para solicitar o veículo."); return false; }

            var record = store.FindByOwner(ownerId);
            bool recoverable = record != null && (record.State == DoctorVehicleStates.Destroyed ||
                record.State == DoctorVehicleStates.Lost || record.State == DoctorVehicleStates.Reserved);
            if (record == null || (recovery ? !recoverable : record.State != DoctorVehicleStates.Available))
            { notify(recovery ? "O veículo não precisa de recuperação neste momento." : "O veículo não está disponível para entrega."); return false; }
            if (!runtime.OwnershipReady)
            { notify("O jogo ainda não liberou a identificação segura do veículo. Consulte characters.log."); return false; }

            bool exists = runtime.TryFindOwned(record, out bool destroyed, out bool occupied, out bool scanComplete);
            if (!scanComplete)
            { notify("Aguarde a verificação segura do veículo e tente novamente."); return false; }
            if (occupied)
            { notify("O " + VehicleName(record) + " já está ocupado; não será movido."); return false; }
            if (destroyed && !recovery)
            {
                if (runtime.TryCapture(record, out var destroyedSnapshot)) record = destroyedSnapshot;
                record.State = DoctorVehicleStates.Destroyed;
                if (store.Save(record)) runtime.EnsureBlip(record, false, VehicleName(record) + " de " + SafeLabel(ownerName, ownerId));
                notify("O " + VehicleName(record) + " está destruído. Use a recuperação gratuita em F6 > Gerenciar médicos.");
                return false;
            }

            if (exists && !recovery)
            {
                if (!runtime.TryCapture(record, out var snapshot))
                { notify("Não foi possível confirmar com segurança o estado do " + VehicleName(record) + "."); return false; }
                record = snapshot;
            }
            else
            {
                if (!runtime.TryFindDeliverySpot(playerLocation, out var location, out string spotError))
                {
                    log("Nearby vehicle delivery spot unavailable for " + ownerId + ": " + spotError);
                    notify("Não foi encontrada uma via livre nas quadras próximas: " + spotError);
                    return false;
                }
                if (exists && !runtime.TryDeleteOwned(record, out occupied, out string deleteError))
                { notify(occupied ? "Recuperação adiada: o veículo está ocupado." : "Não foi possível liberar o veículo anterior: " + deleteError); return false; }
                if (!runtime.TrySpawn(record, location, recovery, out var spawned, out string spawnError))
                {
                    log("Vehicle delivery materialization failed for " + record.Id + ": " + spawnError);
                    notify((recovery ? "Não foi possível recuperar" : "Não foi possível materializar") + " o " + VehicleName(record) + ": " + spawnError);
                    return false;
                }
                record = spawned;
            }

            record.State = DoctorVehicleStates.Available;
            if (!store.Save(record)) log("Delivery vehicle checkpoint will retry for " + record.Id + ": " + store.Error);
            runtime.EnsureBlip(record, true, VehicleName(record) + " de " + SafeLabel(ownerName, ownerId));
            if (!runtime.TryStartDelivery(record, playerLocation, out string startError))
            {
                notify(recovery
                    ? VehicleName(record) + " recuperado, mas o motorista não pôde iniciar: " + startError
                    : "O " + VehicleName(record) + " está disponível, mas não foi possível iniciar a entrega: " + startError);
                return false;
            }

            pendingDeliveryOwner = ownerId;
            activeLabel = ownerName;
            notify(recovery ? VehicleName(record) + " recuperado gratuitamente; motorista a caminho." : "Motorista a caminho com o seu " + VehicleName(record) + ".");
            log((recovery ? "Started recovery delivery for " : "Started driver delivery for ") + VehicleName(record) + " " +
                record.Id + " owned by " + ownerId + ".");
            return true;
        }

        internal bool SimulateLoss(string ownerId, string ownerName)
        {
            var record = store.FindByOwner(ownerId);
            if (record == null || record.State == DoctorVehicleStates.Reserved || record.State == DoctorVehicleStates.Retired)
            { notify("O veículo ainda não está disponível para simular perda."); return false; }
            bool exists = runtime.TryFindOwned(record, out bool destroyed, out bool occupied, out bool complete);
            if (!complete) { notify("Aguarde a verificação da entidade e tente novamente."); return false; }
            if (occupied) { notify("A simulação foi recusada porque o veículo está ocupado."); return false; }
            if (exists && runtime.TryCapture(record, out var current)) record = current;
            record.State = destroyed ? DoctorVehicleStates.Destroyed : DoctorVehicleStates.Lost;
            if (!store.Save(record)) { notify("Não foi possível persistir a simulação: " + store.Error); return false; }
            if (exists && !runtime.TryDeleteOwned(record, out occupied, out string deleteError))
                log("Simulated loss persisted but owned entity cleanup is pending: " + deleteError);
            activeLabel = ownerName;
            runtime.EnsureBlip(record, false, VehicleName(record) + " de " + SafeLabel(ownerName, ownerId));
            notify("Perda simulada com segurança. Abra F6 > Gerenciar médicos e selecione a recuperação gratuita.");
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
            string label = VehicleName(record) + " de " + SafeLabel(ownerName, ownerId);
            return new Dictionary<string, object>
            {
                ["RecordFound"] = true, ["OwnerId"] = record.OwnerId, ["VehicleId"] = record.Id,
                ["OwnershipToken"] = record.OwnershipToken, ["Model"] = record.Model, ["State"] = record.State,
                ["ActiveVehicleId"] = store.ActiveVehicleId(ownerId), ["VehicleCount"] = store.FindAllByOwner(ownerId).Length,
                ["X"] = record.Location?.X, ["Y"] = record.Location?.Y, ["Z"] = record.Location?.Z,
                ["Heading"] = record.Location?.Heading, ["Plate"] = record.Plate,
                ["EngineHealth"] = record.EngineHealth, ["BodyHealth"] = record.BodyHealth,
                ["TankHealth"] = record.TankHealth, ["CanRecover"] = CanRecover(ownerId),
                ["StoreWritable"] = store.Writable, ["StoreError"] = store.Error,
                ["Runtime"] = runtime.CaptureDiagnostics(record, label)
            };
        }

        internal bool RetireOwner(string ownerId)
        {
            var record = store.FindByOwner(ownerId);
            if (record == null) return true;
            if (pendingDeliveryOwner == ownerId) { pendingDeliveryOwner = null; runtime.CancelDelivery(); }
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
            if (activeOwner == null) { lastPlayerVehicleToken = 0; runtime.ClearBlip(); return; }
            if (pendingDeliveryOwner != null) { pendingDeliveryOwner = null; runtime.CancelDelivery(); }
            CheckpointActive();
            activeOwner = null;
            lastPlayerVehicleToken = 0;
            notifiedOwner = null;
            runtime.ClearBlip();
            runtime.CancelDelivery();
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
            if (pendingDeliveryOwner != null) runtime.CancelDelivery();
            pendingDeliveryOwner = null;
            disposed = true;
        }

        private void NotifyOnce(string ownerId, string message)
        { if (notifiedOwner == ownerId) return; notifiedOwner = ownerId; notify(message); }
        private string VehicleName(DoctorVehicleRecord record)
        {
            string display = record == null ? null : runtime.VehicleDisplayName(record.Model);
            return string.IsNullOrWhiteSpace(display) ? "veículo" : display;
        }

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
