using System;
using System.IO;
using GTA;
using LumenSante.Startup;
using LumenSante.Diagnostics;
using System.Windows.Forms;
using LumenSante.Characters;
using LumenSante.Runtime;
using LumenSante.Interface;

namespace LumenSante
{
    public sealed class Plugin : Script
    {
        private readonly PluginStart pluginStart;
        private readonly CharacterCapabilitiesProbe characterProbe;
        private readonly CharacterProvider characters;
        private bool removedOldPreviews;
        private bool pauseHeaderUnavailable;
        private readonly StoryBlipVisibility storyBlips = new StoryBlipVisibility();
        private bool pauseHeaderLogged;
        private bool pauseHeaderAttemptLogged;

        public Plugin()
        {
            Interval = 0;
            characters = new CharacterProvider(Path.Combine(BaseDirectory, "LumenSante"));
            CharacterServices.Provider = characters;
            pluginStart = new PluginStart(Path.Combine(BaseDirectory, "LumenSante"));
            characters.ForgetSession = pluginStart.ForgetCharacter;
            characterProbe = new CharacterCapabilitiesProbe(Path.Combine(BaseDirectory, "LumenSante"));
            Tick += OnTick;
            Aborted += OnAborted;
            KeyDown += OnKeyDown;
            KeyUp += OnKeyUp;
        }

        private void OnTick(object sender, EventArgs args)
        {
            if (!removedOldPreviews && Game.Player.Character != null && Game.Player.Character.Exists())
            {
                removedOldPreviews = true;
                try
                {
                    int removed = CharacterEditorScene.RemoveOrphanedPreviews();
                    if (removed > 0) File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                        DateTime.UtcNow.ToString("O") + " Removed " + removed + " orphaned mugshot previews." + Environment.NewLine);
                }
                catch (Exception error)
                {
                    try { File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                        DateTime.UtcNow.ToString("O") + " Preview cleanup: " + error + Environment.NewLine); } catch { }
                }
            }
            characters.Update();
            string selection = characters.TakeSelectionRequest();
            if (selection != null) pluginStart.Select(selection, characters.SelectionReturnsFromEditor);
            pluginStart.Update();
            storyBlips.Update(characters.ActiveId != null && characters.IsCurrent(characters.ActiveId));
            if (characters.ActiveId != null && !characters.IsOpen)
            {
                // The native phone will be replaced by a doctor phone in a later step.
                GTA.Native.Function.Call(GTA.Native.Hash.DISABLE_CONTROL_ACTION, 0, 27, true);
                GTA.Native.Function.Call(GTA.Native.Hash.DISABLE_CONTROL_ACTION, 2, 27, true);
                if (characters.ActiveBalance is int doctorBalance) DoctorWalletHud.Draw(doctorBalance);
            }
            if (!Game.IsPaused) { pauseHeaderLogged = false; pauseHeaderAttemptLogged = false; }
            UpdatePauseHeader("tick");
        }

        private void OnAborted(object sender, EventArgs args)
        {
            storyBlips.Dispose();
            try { pluginStart.Dispose(); }
            finally
            {
                try { characters.Dispose(); }
                finally { if (ReferenceEquals(CharacterServices.Provider, characters)) CharacterServices.Provider = null; }
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs args)
        {
            // SHVDN does not dispatch Tick while the vanilla pause freezes the game.
            // Keyboard events still arrive, so refresh the header while navigating it.
            UpdatePauseHeader("key down");
            if (args.KeyCode == Keys.F6 && !args.Control && !args.Alt && !args.Shift)
            {
                if (pluginStart.CanOpenCharacterMenu && !characters.IsOpen && !Game.IsPaused && !Game.IsCutsceneActive && !Game.IsMissionActive &&
                    Game.Player.Character != null && Game.Player.Character.Exists() && !Game.Player.Character.IsDead)
                    characters.OpenManager();
                return;
            }
            if (characters.IsOpen) return;
            if (args.KeyCode != Keys.F9 || !args.Control || args.Alt || args.Shift) return;
            try
            {
                characterProbe.Capture(characters.ActiveId, characters.ActiveBalance);
                GTA.UI.Notification.PostTicker("Lumen Santé: diagnóstico salvo em LumenSante/diagnostics.", false, false);
            }
            catch (Exception error)
            {
                GTA.UI.Notification.PostTicker("Lumen Santé: falha ao salvar diagnóstico: " + error.Message, false, false);
            }
        }

        private void OnKeyUp(object sender, KeyEventArgs args)
        {
            // Escape release happens after the frontend has opened on many setups.
            UpdatePauseHeader("key up");
        }

        private void UpdatePauseHeader(string source)
        {
            if (pauseHeaderUnavailable || string.IsNullOrWhiteSpace(characters.ActiveName)) return;
            try
            {
                if (!PauseIdentityHeader.Update(characters.ActiveName, characters.ActiveBalance))
                {
                    if (!pauseHeaderAttemptLogged && Game.IsPaused)
                    {
                        pauseHeaderAttemptLogged = true;
                        File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                            DateTime.UtcNow.ToString("O") + " Pause header call rejected via " + source + "." + Environment.NewLine);
                    }
                    return;
                }
                if (pauseHeaderLogged) return;
                pauseHeaderLogged = true;
                File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                    DateTime.UtcNow.ToString("O") + " Pause header call accepted via " + source +
                    " for '" + characters.ActiveName + "'." + Environment.NewLine);
            }
            catch (Exception error)
            {
                pauseHeaderUnavailable = true;
                try { File.AppendAllText(Path.Combine(BaseDirectory, "LumenSante", "characters.log"),
                    DateTime.UtcNow.ToString("O") + " Pause header unavailable: " + error + Environment.NewLine); } catch { }
            }
        }
    }
}
