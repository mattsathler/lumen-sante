using System;
using LumenSante.Persistence;

namespace LumenSante.Startup
{
    internal sealed class StartupFlow : IDisposable
    {
        internal enum Phase { Waiting, LeavingResidence, Ascending, Darkening, Creating, Preparing, Streaming, Timelapse, Descending, Finished }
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
        internal const int TimelapseMilliseconds = 3000;
        private DateTime? targetTime, originalTime;
        private DateTime animationStart;
        private long lastUpdate;
        internal bool SessionReady => State == Phase.Finished && canSave;
        private bool moved, fallback, creating, ownsTransition, canSave, disposed;
        private readonly string requestedId;
        private bool directArrival;
        private readonly bool restoreCharacter;
        private readonly Func<CharacterLocation, bool, bool> prepareArrival;
        private readonly Func<string,CharacterLocation,CharacterLocation> exterior;
        private long populationFade = -1;
        private bool returnViewPrepared;
        internal Phase State { get; private set; }

        internal StartupFlow(IStartupWorld world, CharacterSessionStore store,
            Func<ICharacterProvider> resolveProvider, Action<string> log, string requestedId = null,
            bool returnFromEditor = false, bool restoreCharacter = true,
            Func<CharacterLocation, bool, bool> prepareArrival = null,
            Func<string,CharacterLocation,CharacterLocation> exterior = null)
        {
            this.exterior=exterior;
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
                    if (canSave && now >= nextSave)
                    {
                        nextSave = now + 5000;
                        try { SaveSession(); }
                        catch (Exception error) { log("Session autosave failed: " + error.Message); }
                    }
                    return;
                }
                if (State == Phase.Waiting)
                {
                    // A restored apartment may have no collision until its interior is enabled.
                    if (!world.Ready && !(world.ReadyExceptCollision &&
                        exterior?.Invoke(store.LastCharacterId,world.Capture())!=null))
                    { readySince = -1; return; }
                    if (readySince < 0) readySince = now;
                    if (!directArrival && now - readySince < 1500) return;
                    origin = world.Capture();
                    handle = world.PlayerHandle;
                    provider = resolveProvider();
                    characterId = directArrival ? requestedId : requestedId ?? store.LastCharacterId;
                    if (string.IsNullOrWhiteSpace(characterId) || provider == null || !provider.Contains(characterId)) characterId = null;
                    ownsTransition = true;
                    // The live visit belongs to the departing doctor, even when another one was selected.
                    var door=exterior?.Invoke(store.LastCharacterId ?? characterId,origin);
                    if (door!=null)
                    {
                        origin=door;
                        world.FadeOut();
                        Enter(Phase.LeavingResidence,now);
                        return;
                    }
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
                    case Phase.LeavingResidence:
                        if (now-entered>15000) { Fail("Residence exterior did not load."); break; }
                        if (!world.Dark) break;
                        world.RequestCollision(origin);
                        if (!moved)
                        {
                            moved=true;
                            world.Move(origin);
                            break;
                        }
                        if (!world.CollisionReady) break;
                        var placed=world.Capture();
                        if (Math.Abs(placed.X-origin.X)>2f || Math.Abs(placed.Y-origin.Y)>2f ||
                            Math.Abs(placed.Z-origin.Z)>2f) break;
                        log("Residence exterior ready before character restore.");
                        if (characterId==null)
                        {
                            if (directArrival) ReturnWithoutProfile(now);
                            else Enter(Phase.Darkening,now);
                            break;
                        }
                        directArrival=true;
                        RestoreAndStream(now);
                        break;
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
                            BeginArrival(now);
                        }
                        else if (now - entered > 15000)
                        {
                            CharacterLocation safe = characterId == null ? origin : provider.GetSafeLocation(characterId);
                            if (!fallback && safe != null && safe.IsValid)
                            {
                                fallback = true;
                                destination = exterior?.Invoke(characterId,safe) ?? safe.Copy();
                                world.Move(destination);
                                entered = now;
                                world.Notify("Lumen Santé: usando o ponto seguro do médico.");
                            }
                            else Fail("Destination collision did not load.");
                        }
                        break;
                    case Phase.Timelapse:
                        if (!provider.IsCurrent(characterId)) { Fail("Doctor changed during timelapse."); break; }
                        double elapsed = Math.Min(1d, (now - entered) / (double)TimelapseMilliseconds);
                        var target = targetTime.Value;
                        if (elapsed < 1)
                        {
                            double progress = elapsed * elapsed * (3 - 2 * elapsed);
                            world.GameTime = animationStart.AddSeconds(Math.Floor((target - animationStart).TotalSeconds * progress));
                        }
                        else
                        {
                            world.GameTime = target;
                            world.Descend();
                            Enter(Phase.Descending, now);
                        }
                        break;
                    case Phase.Descending:
                        if (!world.Switching && world.Visible)
                        {
                            if (characterId != null && !provider.IsCurrent(characterId)) { Fail("Active profile changed during arrival."); break; }
                            world.Cleanup(true);
                            world.ReleasePlayerMovement();
                            if (characterId != null)
                            {
                                // The native player switch may advance or replace the clock during descent.
                                if (targetTime.HasValue)
                                {
                                    world.GameTime = targetTime.Value;
                                    if (world.GameTime != targetTime.Value)
                                    { Fail("Game clock did not accept the saved date and time."); break; }
                                }
                                DateTime arrived = targetTime ?? world.GameTime;
                                if (!store.SelectCharacter(characterId, SessionPosition(), arrived))
                                { Fail("Could not persist character selection."); break; }
                                log($"Session clock ready: {arrived:yyyy-MM-dd HH:mm:ss}.");
                                originalTime = null;
                            }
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

        private CharacterLocation SessionPosition()
        {
            var position=world.Capture();
            return exterior?.Invoke(characterId,position) ?? position;
        }

        private void SaveSession()
        {
            if (!canSave || world.PlayerHandle != handle || provider == null || !provider.IsCurrent(characterId)) return;
            if (world.Ready) store.SavePosition(characterId, SessionPosition(), world.GameTime);
            else if (world.CanSaveClock) store.SaveGameTime(characterId, world.GameTime);
        }

        private void BeginArrival(long now)
        {
            targetTime = characterId != null && restoreCharacter ? store.GetGameTime(characterId) : null;
            if (targetTime.HasValue)
            {
                var target = targetTime.Value;
                var current = world.GameTime;
                originalTime = current;
                // Interpolate only the daylight cycle. Never replay years of skipped calendar days.
                animationStart = target.Date + current.TimeOfDay;
                if (animationStart > target || (animationStart == target && current.Date != target.Date))
                    animationStart = animationStart.AddDays(-1);
                if (current != target)
                {
                    log($"Session clock transition: {current:yyyy-MM-dd HH:mm:ss} -> {target:yyyy-MM-dd HH:mm:ss}.");
                    world.FadeIn();
                    Enter(Phase.Timelapse, now);
                    return;
                }
            }
            world.Descend();
            world.FadeIn();
            Enter(Phase.Descending, now);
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
            var door=exterior?.Invoke(characterId,destination);
            if (door!=null) log("Redirecting saved residence interior to exterior door.");
            destination = door ?? destination.Copy();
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
            if (originalTime.HasValue)
            {
                try { world.GameTime = originalTime.Value; }
                catch (Exception error) { log("Clock rollback failed: " + error.Message); }
                originalTime = null;
            }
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
                SaveSession();
            }
            catch (Exception error) { log("Final session save failed: " + error.Message); }
            finally
            {
                if (ownsTransition || creating) Fail("Script unloaded during startup.");
                disposed = true;
            }
        }
    }
}
