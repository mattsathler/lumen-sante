using System;
using LumenSante.Persistence;

namespace LumenSante.Startup
{
    internal sealed class StartupFlow : IDisposable
    {
        internal enum Phase { Waiting, Ascending, Darkening, Creating, Preparing, Streaming, Descending, Finished }
        private readonly IStartupWorld world;
        private readonly CharacterSessionStore store;
        private readonly Func<ICharacterProvider> resolveProvider;
        private readonly Action<string> log;
        private ICharacterProvider provider;
        private CharacterLocation origin, destination;
        private string characterId;
        private int handle;
        private int cleanupAttempts;
        private long nextCleanup;
        private long entered, readySince = -1, nextSave;
        private long lastUpdate;
        private bool moved, fallback, creating, ownsTransition, canSave, disposed;
        private readonly string requestedId;
        internal Phase State { get; private set; }

        internal StartupFlow(IStartupWorld world, CharacterSessionStore store,
            Func<ICharacterProvider> resolveProvider, Action<string> log, string requestedId = null)
        {
            this.world = world;
            this.store = store;
            this.resolveProvider = resolveProvider;
            this.log = log;
            this.requestedId = requestedId;
        }

        internal void Update(long now)
        {
            if (disposed) return;
            try
            {
                if (world.Paused)
                {
                    entered += Math.Max(0, now - lastUpdate);
                    readySince = -1;
                    lastUpdate = now;
                    return;
                }
                lastUpdate = now;
                if (State == Phase.Finished)
                {
                    if ((ownsTransition || creating) && cleanupAttempts < 4 && now >= nextCleanup)
                    {
                        TryCleanup();
                        nextCleanup = now + 1000;
                    }
                    if (canSave && now >= nextSave && world.Ready && world.PlayerHandle == handle &&
                        provider != null && provider.IsCurrent(characterId))
                    {
                        store.SavePosition(characterId, world.Capture());
                        nextSave = now + 5000;
                    }
                    return;
                }
                if (State == Phase.Waiting)
                {
                    if (!world.Ready) { readySince = -1; return; }
                    if (readySince < 0) readySince = now;
                    if (now - readySince < 1500) return;
                    origin = world.Capture();
                    handle = world.PlayerHandle;
                    provider = resolveProvider();
                    characterId = requestedId ?? store.LastCharacterId;
                    if (string.IsNullOrWhiteSpace(characterId) || provider == null || !provider.Contains(characterId)) characterId = null;
                    ownsTransition = true;
                    world.Ascend();
                    Enter(Phase.Ascending, now);
                    return;
                }

                if (!world.PlayerAlive || (State != Phase.Creating && world.PlayerHandle != handle) || world.Interrupted)
                { Fail("Startup interrupted by game/player state."); return; }

                switch (State)
                {
                    case Phase.Ascending:
                        if (world.AtAltitude)
                        {
                            if (characterId == null) { world.FadeOut(); Enter(Phase.Darkening, now); }
                            else RestoreAndStream(now);
                        }
                        else if (now - entered > 20000) Fail("Native ascent timed out.");
                        break;
                    case Phase.Darkening:
                        if (world.Dark)
                        {
                            // Release only our switch, keeping the owned fade for the creation UI.
                            world.Cleanup(false);
                            if (provider == null)
                            {
                                FinishWithoutCharacter("Character Selection not installed.",
                                    "Lumen Santé: abertura concluída. Seleção de médicos disponível na próxima etapa.");
                                break;
                            }
                            creating = true;
                            provider.BeginCreation();
                            handle = world.PlayerHandle;
                            Enter(Phase.Creating, now);
                        }
                        else if (now - entered > 5000) Fail("Fade to character creation timed out.");
                        break;
                    case Phase.Creating:
                        string selected;
                        CharacterCreationStatus result = provider.PollCreation(out selected);
                        // A creator may legitimately replace the player model while customizing.
                        handle = world.PlayerHandle;
                        if (result == CharacterCreationStatus.Confirmed)
                        {
                            if (!provider.Contains(selected)) { Fail("Creator returned an invalid profile."); break; }
                            characterId = selected;
                            CloseCreation();
                            RestoreAndStream(now);
                        }
                        else if (result == CharacterCreationStatus.Cancelled || result == CharacterCreationStatus.Unavailable)
                            FinishWithoutCharacter("Creation ended: " + result,
                                result == CharacterCreationStatus.Cancelled ? "Lumen Santé: criação cancelada." : "Lumen Santé: criação de médico indisponível.");
                        // User-controlled editing has no timeout; the provider must provide cancel.
                        break;
                    case Phase.Preparing:
                        if (now - entered > 15000) Fail("Character model preparation timed out.");
                        else RestoreAndStream(now);
                        break;
                    case Phase.Streaming:
                        world.RequestCollision(destination);
                        if (world.CollisionReady)
                        {
                            world.Descend();
                            world.FadeIn();
                            Enter(Phase.Descending, now);
                        }
                        else if (now - entered > 15000)
                        {
                            CharacterLocation safe = provider.GetSafeLocation(characterId);
                            if (!fallback && safe != null && safe.IsValid)
                            {
                                fallback = true;
                                destination = safe.Copy();
                                world.Move(destination);
                                entered = now;
                                world.Notify("Lumen Santé: usando o ponto seguro do médico.");
                            }
                            else Fail("Destination collision did not load.");
                        }
                        break;
                    case Phase.Descending:
                        if (!world.Switching && world.Visible)
                        {
                            if (!provider.IsCurrent(characterId)) { Fail("Active profile changed during arrival."); break; }
                            world.Cleanup(true);
                            world.ReleasePlayerMovement();
                            if (!store.SelectCharacter(characterId, world.Capture()))
                            { Fail("Could not persist character selection."); break; }
                            ownsTransition = false;
                            moved = false;
                            canSave = true;
                            nextSave = now + 5000;
                            Enter(Phase.Finished, now);
                        }
                        else if (now - entered > 25000) Fail("Native descent timed out.");
                        break;
                }
            }
            catch (Exception error) { Fail(error.ToString()); }
        }

        private void RestoreAndStream(long now)
        {
            if (provider is ICharacterPreparation preparation && !preparation.PrepareForRestore(characterId))
            {
                if (State != Phase.Preparing) Enter(Phase.Preparing, now);
                return;
            }
            if (!provider.Restore(characterId)) throw new InvalidOperationException("Could not restore selected character.");
            handle = world.PlayerHandle;
            if (!world.PlayerAlive || !provider.IsCurrent(characterId)) throw new InvalidOperationException("Restored character not active.");
            destination = store.GetLastPosition(characterId) ?? provider.GetSafeLocation(characterId);
            if (destination == null || !destination.IsValid) throw new InvalidOperationException("No valid return/safe location for character.");
            destination = destination.Copy();
            moved = true;
            world.Move(destination);
            world.RequestCollision(destination);
            Enter(Phase.Streaming, now);
        }

        private void Enter(Phase phase, long now)
        {
            State = phase;
            entered = now;
            log("Startup: " + phase);
        }

        private void CloseCreation()
        {
            if (!creating) return;
            provider.CloseCreation();
            creating = false;
        }

        private void FinishWithoutCharacter(string reason, string notice)
        {
            canSave = false;
            CloseCreation();
            world.Cleanup(true);
            ownsTransition = false;
            State = Phase.Finished;
            log("Startup completed without character: " + reason);
            world.Notify(notice);
        }

        private void Fail(string reason)
        {
            log("Startup recovery: " + reason);
            canSave = false;
            try
            {
                // An external character switch/cutscene owns the new position; don't teleport it.
                if (moved && origin != null && world.PlayerAlive && world.PlayerHandle == handle && !world.Interrupted)
                    world.Move(origin);
            }
            catch (Exception error) { log(error.Message); }
            TryCleanup();
            State = Phase.Finished;
            try { world.Notify("Lumen Santé: abertura interrompida. Consulte scripts/LumenSante/startup.log."); } catch { }
        }

        private void TryCleanup()
        {
            if (!ownsTransition && !creating) return;
            cleanupAttempts++;
            try { CloseCreation(); }
            catch (Exception error) { log("Creator cleanup failed: " + error.Message); }
            if (!ownsTransition) return;
            try { world.Cleanup(true); ownsTransition = false; }
            catch (Exception error) { log("Cleanup attempt " + cleanupAttempts + " failed: " + error.Message); }
        }

        public void Dispose()
        {
            if (disposed) return;
            try
            {
                if (canSave && world.Ready && world.PlayerHandle == handle && provider != null && provider.IsCurrent(characterId))
                    store.SavePosition(characterId, world.Capture());
            }
            catch (Exception error) { log("Final position save failed: " + error.Message); }
            finally
            {
                if (ownsTransition || creating) Fail("Script unloaded during startup.");
                disposed = true;
            }
        }
    }
}
