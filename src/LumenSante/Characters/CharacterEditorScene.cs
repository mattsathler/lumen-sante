using System;
using System.Diagnostics;
using GTA;
using GTA.Native;
using LumenSante.Runtime;

namespace LumenSante.Characters
{
    internal sealed class CharacterEditorScene : IDisposable
    {
        // The maintransition preview anchor is above the standing floor in Story Mode.
        private const float X = 409.02f, Y = -1000.8f, Z = -100f;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private int preview, camera, originalPlayer;
        private readonly MugshotInterior interior;
        private bool wasFrozen, wasVisible, focus, rendering, applied, closeup;
        private bool? female;
        private bool defaults;
        private CharacterAppearance appearance;
        internal bool Ready => preview != 0 && applied;
        internal int PedHandle => preview;
        internal CharacterEditorScene(Action<string> log)
        { interior = new MugshotInterior(new NativeMugshotStreaming(), log); }

        internal static int RemoveOrphanedPreviews()
        {
            int removed = 0;
            int player = Game.Player.Character?.Handle ?? 0;
            uint male = NativeCharacterAppearance.Model(false), female = NativeCharacterAppearance.Model(true);
            foreach (var ped in World.GetAllPeds())
            {
                if (ped == null || !ped.Exists() || ped.Handle == player || !ped.IsPositionFrozen) continue;
                uint model = unchecked((uint)ped.Model.Hash);
                if (model != male && model != female) continue;
                var position = ped.Position;
                if (Math.Abs(position.X - X) > .5f || Math.Abs(position.Y - Y) > .5f ||
                    position.Z < -101f || position.Z > -97f) continue;
                ped.Delete();
                removed++;
            }
            return removed;
        }

        internal void Open(CharacterAppearance value, bool resetClothing)
        {
            appearance = value; defaults = resetClothing;
            RemoveOrphanedPreviews();
            var player = Game.Player.Character;
            originalPlayer = player.Handle;
            wasFrozen = player.IsPositionFrozen;
            wasVisible = player.IsVisible;
            player.IsPositionFrozen = true;
            player.IsVisible = false;
            focus = true;
            Function.Call(Hash.SET_FOCUS_POS_AND_VEL, X, Y, Z, 0f, 0f, 0f);
            clock.Restart();
        }

        internal void Update()
        {
            if (appearance == null) return;
            if (Game.Player.Character == null || Game.Player.Character.Handle != originalPlayer)
                throw new InvalidOperationException("O personagem do jogador foi alterado durante a edição.");
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, X, Y, Z);
            if (female != appearance.Female)
            {
                if (preview != 0) { DeletePreview(); }
                female = null; applied = false;
                if (!NativeCharacterAppearance.Prepare(appearance.Female))
                {
                    if (clock.ElapsedMilliseconds > 15000) throw new TimeoutException("Modelo de prévia indisponível.");
                    return;
                }
                if (!interior.Update())
                {
                    if (clock.ElapsedMilliseconds > 15000) throw new TimeoutException("Interior mugshot indisponível: " + interior.Status);
                    return;
                }
                preview = Function.Call<int>(Hash.CREATE_PED, 4, NativeCharacterAppearance.Model(appearance.Female), X, Y, Z, 0f, false, false);
                if (preview == 0) throw new InvalidOperationException("Não foi possível criar a prévia.");
                female = appearance.Female;
                Function.Call(Hash.SET_ENTITY_AS_MISSION_ENTITY, preview, true, true);
                Function.Call(Hash.FREEZE_ENTITY_POSITION, preview, true);
                Function.Call(Hash.SET_ENTITY_INVINCIBLE, preview, true);
                Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, preview, true);
                if (defaults) { NativeCharacterAppearance.DefaultClothing(preview, appearance); defaults = false; }
                NativeCharacterAppearance.Apply(preview, appearance);
                applied = true;
                if (camera == 0)
                {
                    camera = Function.Call<int>(Hash.CREATE_CAM, "DEFAULT_SCRIPTED_CAMERA", true);
                    if (camera == 0) throw new InvalidOperationException("Câmera de prévia indisponível.");
                    FocusFace(closeup);
                    rendering = true;
                    Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false);
                }
                Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
            }
        }
        internal void ResetUniform(CharacterAppearance preset)
        {
            appearance = preset;
            if (female == preset.Female) Changed();
            else clock.Restart();
        }

        internal void FocusFace(bool value)
        {
            closeup = value;
            if (camera == 0) return;
            // The observed preview faces this side of the room. The opposite side is outside the MLO.
            Function.Call(Hash.SET_CAM_COORD, camera, X, Y + (value ? 1.3f : 3.1f), Z + (value ? 1.65f : 1.35f));
            Function.Call(Hash.POINT_CAM_AT_COORD, camera, X, Y, Z + (value ? 1.6f : 1.0f));
            Function.Call(Hash.SET_CAM_FOV, camera, value ? 30f : 42f);
        }
        internal void Changed(bool genderChanged = false, bool heritageChanged = false)
        {
            if (genderChanged) { defaults = true; clock.Restart(); }
            else if (Ready) NativeCharacterAppearance.Apply(preview, appearance, heritageChanged);
        }
        internal void Frame()
        {
            // Native switch cleanup can reset the rendering camera after creation.
            // Reassert ownership only once the preview and its streaming scene are ready.
            if (Ready && camera != 0)
            {
                Function.Call(Hash.SET_CAM_ACTIVE, camera, true);
                Function.Call(Hash.RENDER_SCRIPT_CAMS, true, false, 0, true, false);
            }
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 2);
            Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
        }
        private void DeletePreview()
        {
            if (preview == 0) return;
            int handle = preview;
            if (Function.Call<bool>(Hash.DOES_ENTITY_EXIST, handle)) Entity.FromHandle(handle)?.Delete();
            preview = 0;
        }
        public void Dispose()
        {
            try { if (rendering) Function.Call(Hash.RENDER_SCRIPT_CAMS, false, false, 0, true, false); }
            finally
            {
                rendering = false;
                try { if (camera != 0) Function.Call(Hash.DESTROY_CAM, camera, false); }
                finally
                {
                    camera = 0;
                    try { DeletePreview(); }
                    finally
                    {
                        try { if (focus) Function.Call(Hash.CLEAR_FOCUS); }
                        finally
                        {
                            focus = false;
                            try { interior.Dispose(); }
                            finally
                            {
                                Function.Call(Hash.SET_MODEL_AS_NO_LONGER_NEEDED, NativeCharacterAppearance.Model(false));
                                Function.Call(Hash.SET_MODEL_AS_NO_LONGER_NEEDED, NativeCharacterAppearance.Model(true));
                                if (originalPlayer != 0 && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, originalPlayer))
                                {
                                    Function.Call(Hash.FREEZE_ENTITY_POSITION, originalPlayer, wasFrozen);
                                    Function.Call(Hash.SET_ENTITY_VISIBLE, originalPlayer, wasVisible, false);
                                }
                                appearance = null;
                                originalPlayer = 0;
                                Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
                            }
                        }
                    }
                }
            }
        }
    }
}
