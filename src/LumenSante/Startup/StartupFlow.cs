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
        private bool directArrival;
        private readonly bool restoreCharacter;
        private readonly Func<CharacterLocation, bool, bool> prepareArrival;
        private long populationFade = -1;
        private bool returnViewPrepared;
        internal Phase State { get; private set; }

        internal StartupFlow(IStartupWorld world, CharacterSessionStore store,
            Func<ICharacterProvider> resolveProvider, Action<string> log, string requestedId = null,
            bool returnFromEditor = false, bool restoreCharacter = true,
            Func<CharacterLocation, bool, bool> prepareArrival = null)
        {
            this.prepareArrival = prepareArrival;
            this.world = world;
            this.store = store;
            this.resolveProvider = resolveProvider;
            this.log = log;
            this.requestedId = requestedId;
            directArrival = returnFromEditor;
            this.restoreCharacter = restoreCharacter;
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
                if (returnViewPrepared && State != Phase.Finished && world is IEditorReturnWorld returnFrame)
                    returnFrame.FrameReturnFromSky();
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
                    if (!directArrival && now - readySince < 1500) return;
                    origin = world.Capture();
                    handle = world.PlayerHandle;
                    provider = resolveProvider();
                    characterId = directArrival ? requestedId : requestedId ?? store.LastCharacterId;
                    if (string.IsNullOrWhiteSpace(characterId) || provider == null || !provider.Contains(characterId)) characterId = null;
                    ownsTransition = true;
                    if (directArrival)
                    {
                        if (characterId != null) RestoreAndStream(now);
                        else ReturnWithoutProfile(now);
                        return;
                    }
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
                            directArrival = true;
                            CloseCreation();
                            RestoreAndStream(now);
                        }
                        else if (result == CharacterCreationStatus.Cancelled)
                        {
                            CloseCreation();
                            ReturnWithoutProfile(now);
                        }
                        else if (result == CharacterCreationStatus.Unavailable)
                            FinishWithoutCharacter("Creation ended: " + result,
                                "Lumen Santé: criação de médico indisponível.");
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
                            // Only the initial flow can populate a nearby destination under cover.
                            if (prepareArrival != null && now - entered < 12000 &&
                                (populationFade < 0 || now - populationFade < 4500) &&
                                !prepareArrival(destination, world.Dark))
                            {
                                if (populationFade < 0)
                                {
                                    populationFade = now;
                                    if (!world.Dark) world.FadeOut();
                                }
                                break;
                            }
                            world.Descend();
                            world.FadeIn();
                            Enter(Phase.Descending, now);
                        }
                        else if (now - entered > 15000)
                        {
                            CharacterLocation safe = characterId == null ? origin : provider.GetSafeLocation(characterId);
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
                            if (characterId != null && !provider.IsCurrent(characterId)) { Fail("Active profile changed during arrival."); break; }
                            world.Cleanup(true);
                            world.ReleasePlayerMovement();
                            if (characterId != null && !store.SelectCharacter(characterId, world.Capture()))
                            { Fail("Could not persist character selection."); break; }
                            ownsTransition = false;
                            moved = false;
                            canSave = characterId != null;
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
            PrepareReturnView();
            if (directArrival && !restoreCharacter && provider != null && provider.IsCurrent(characterId))
            {
                // Discard keeps the live doctor untouched; only animate back to the position
                // captured before editing. Replacing the same player model here is redundant
                // and can stall the Legacy player switch path.
                log("Editor return: discard keeps the current doctor and player model.");
                destination = origin.Copy();
                moved = true;
                world.Move(destination);
                world.RequestCollision(destination);
                Enter(Phase.Streaming, now);
                return;
            }
            log("Startup: preparing character model " + characterId + ".");
            if (provider is ICharacterPreparation preparation && !preparation.PrepareForRestore(characterId))
            {
                if (State != Phase.Preparing) Enter(Phase.Preparing, now);
                return;
            }
            log("Startup: character model prepared " + characterId + ".");
            log("Startup: restoring character " + characterId + ".");
            if (!provider.Restore(characterId)) throw new InvalidOperationException("Could not restore selected character.");
            log("Startup: character restore returned " + characterId + ".");
            handle = world.PlayerHandle;
            if (!world.PlayerAlive || !provider.IsCurrent(characterId)) throw new InvalidOperationException("Restored character not active.");
            log("Startup: character restored; preparing return position.");
            destination = store.GetLastPosition(characterId) ?? provider.GetSafeLocation(characterId);
            if (destination == null || !destination.IsValid) throw new InvalidOperationException("No valid return/safe location for character.");
            destination = destination.Copy();
            moved = true;
            world.Move(destination);
            world.RequestCollision(destination);
            Enter(Phase.Streaming, now);
        }

        private void PrepareReturnView()
        {
            if (!directArrival || returnViewPrepared) return;
            if (world is IEditorReturnWorld returning) returning.BeginReturnFromSky();
            returnViewPrepared = true;
            log("Editor return: sky camera prepared before restoring appearance.");
        }

        private void ReturnWithoutProfile(long now)
        {
            directArrival = true;
            characterId = null;
            PrepareReturnView();
            destination = origin.Copy();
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
