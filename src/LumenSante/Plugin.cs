using System;
using System.IO;
using GTA;
using LumenSante.Startup;
using LumenSante.Diagnostics;
using System.Windows.Forms;
using LumenSante.Characters;
using LumenSante.Runtime;

namespace LumenSante
{
    public sealed class Plugin : Script
    {
        private readonly PluginStart pluginStart;
        private readonly CharacterCapabilitiesProbe characterProbe;
        private readonly CharacterProvider characters;
        private bool removedOldPreviews;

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
            if (selection != null) pluginStart.Select(selection);
            pluginStart.Update();
            PauseIdentityHeader.Update(characters.ActiveName);
        }

        private void OnAborted(object sender, EventArgs args)
        {
            try { pluginStart.Dispose(); }
            finally
            {
                try { characters.Dispose(); }
                finally { if (ReferenceEquals(CharacterServices.Provider, characters)) CharacterServices.Provider = null; }
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs args)
        {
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
                characterProbe.Capture(characters.ActiveId);
                GTA.UI.Notification.PostTicker("Lumen Santé: diagnóstico salvo em LumenSante/diagnostics.", false, false);
            }
            catch (Exception error)
            {
                GTA.UI.Notification.PostTicker("Lumen Santé: falha ao salvar diagnóstico: " + error.Message, false, false);
            }
        }
    }
}
