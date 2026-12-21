using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Native;
using LumenSante.Characters;

namespace LumenSante.Runtime
{
    internal static class NativeCharacterAppearance
    {
        private static readonly Hash IsPedPropValid = (Hash)0x2B16A3BFF1FBCE49;
        private static string mpClothesDirectory;

        internal static void ConfigureHairCatalog(string scriptBaseDirectory, System.Action<string> log)
        {
            mpClothesDirectory = FindMpClothesDirectory(scriptBaseDirectory);
            if (mpClothesDirectory == null) log?.Invoke("Hair catalog: mpclothes folder not found; using native drawable checks.");
            else log?.Invoke("Hair catalog: reading installed models from " + mpClothesDirectory + ".");
        }

        private static string FindMpClothesDirectory(string startDirectory)
        {
            if (string.IsNullOrWhiteSpace(startDirectory)) return null;
            DirectoryInfo current;
            try { current = new DirectoryInfo(Path.GetFullPath(startDirectory)); }
            catch { return null; }

            while (current != null)
            {
                string modsPack = Path.Combine(current.FullName, "mods", "update", "x64", "dlcpacks", "mpclothes");
                if (Directory.Exists(modsPack)) return modsPack;
                string basePack = Path.Combine(current.FullName, "update", "x64", "dlcpacks", "mpclothes");
                if (Directory.Exists(basePack)) return basePack;
                current = current.Parent;
            }
            return null;
        }

        internal static uint Model(bool female) => Function.Call<uint>(Hash.GET_HASH_KEY, female ? "mp_f_freemode_01" : "mp_m_freemode_01");
        internal static bool Prepare(bool female)
        {
            uint hash = Model(female);
            Function.Call(Hash.REQUEST_MODEL, hash);
            return Function.Call<bool>(Hash.HAS_MODEL_LOADED, hash);
        }
        internal static CharacterLocation Capture()
        {
            var ped = Game.Player.Character;
            var p = ped.Position;
            return new CharacterLocation { X = p.X, Y = p.Y, Z = p.Z, Heading = ped.Heading };
        }
        internal static void DefaultClothing(int ped, CharacterAppearance value)
        {
            Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, ped);
            for (int i = 0; i < 12; i++)
            {
                value.Clothing[i] = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, ped, i);
                value.Textures[i] = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, ped, i);
            }
        }
        internal static int[] GetValidHairDrawables(int ped, bool female, System.Action<string> log = null)
        {
            int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped, 2);
            var drawables = new List<int>(count > 0 ? count : 0);

            bool catalogAvailable = MpClothesHairCatalog.TryRead(
                mpClothesDirectory, female, out int mpClothesCapacity,
                out HashSet<int> mpClothesHair, out string catalogDetails);
            if (catalogAvailable && mpClothesCapacity > 0 && count >= mpClothesCapacity)
            {
                int addonStart = count - mpClothesCapacity;
                for (int drawable = 0; drawable < addonStart; drawable++)
                    if (IsValidHairDrawable(ped, drawable)) drawables.Add(drawable);

                var orderedHair = new List<int>(mpClothesHair);
                orderedHair.Sort();
                foreach (int localDrawable in orderedHair)
                {
                    int drawable = addonStart + localDrawable;
                    if (localDrawable >= 0 && localDrawable < mpClothesCapacity && drawable < count)
                        drawables.Add(drawable);
                }
                log?.Invoke("Hair catalog: " + catalogDetails + "; mapped mpclothes range " + addonStart + "-" + (count - 1) + ".");
                return drawables.ToArray();
            }

            if (mpClothesDirectory != null && !catalogAvailable)
                log?.Invoke("Hair catalog unavailable: " + catalogDetails + "; using native drawable checks for all slots.");
            else if (catalogAvailable && count < mpClothesCapacity)
                log?.Invoke("Hair catalog capacity " + mpClothesCapacity + " exceeds reported drawable count " + count + "; using native drawable checks for all slots.");

            for (int drawable = 0; drawable < count; drawable++)
                if (IsValidHairDrawable(ped, drawable)) drawables.Add(drawable);
            return drawables.ToArray();
        }

        private static bool IsValidHairDrawable(int ped, int drawable) =>
            drawable >= 0 &&
            Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, 2, drawable) > 0 &&
            Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, ped, 2, drawable, 0);

        internal static int[] GetValidClothingDrawables(int ped, int component)
        {
            int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped, component);
            return PickerValueRules.Filter(count, drawable =>
            {
                int textures = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, component, drawable);
                for (int texture = 0; texture < textures; texture++)
                    if (Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, ped, component, drawable, texture)) return true;
                return false;
            });
        }

        internal static int[] GetValidClothingTextures(int ped, int component, int drawable)
        {
            int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, component, drawable);
            return PickerValueRules.Filter(count, texture =>
                Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, ped, component, drawable, texture));
        }

        internal static int[] GetValidPropDrawables(int ped, int prop)
        {
            int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, ped, prop);
            return PickerValueRules.Filter(count, drawable =>
            {
                int textures = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped, prop, drawable);
                for (int texture = 0; texture < textures; texture++)
                    if (Function.Call<bool>(IsPedPropValid, ped, prop, drawable, texture)) return true;
                return false;
            }, includeNone: true);
        }

        internal static int[] GetValidPropTextures(int ped, int prop, int drawable)
        {
            int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped, prop, drawable);
            return PickerValueRules.Filter(count, texture =>
                Function.Call<bool>(IsPedPropValid, ped, prop, drawable, texture));
        }

        internal static void Apply(int ped, CharacterAppearance value, bool rebuildHeadBlend = true)
        {
            if (rebuildHeadBlend)
                Function.Call(Hash.SET_PED_HEAD_BLEND_DATA, ped, value.Father, value.Mother, 0,
                    value.Father, value.Mother, 0, value.ShapeMix, value.SkinMix, 0f, false);
            for (int i = 0; i < 20; i++) Function.Call(Hash.SET_PED_MICRO_MORPH, ped, i, value.Features[i]);
            for (int i = 0; i < 13; i++)
            {
                int style = value.Overlays[i];
                if (style >= Function.Call<int>(Hash.GET_PED_HEAD_OVERLAY_NUM, i)) style = -1;
                Function.Call(Hash.SET_PED_HEAD_OVERLAY, ped, i, style < 0 ? 255 : style, value.Opacity[i]);
            }
            for (int i = 1; i < 12; i++)
            {
                if (i == 2) continue;
                int drawable = value.Clothing[i];
                int[] validDrawables = GetValidClothingDrawables(ped, i);
                if (!PickerValueRules.Contains(validDrawables, drawable))
                {
                    if (validDrawables.Length == 0) continue;
                    drawable = validDrawables[0];
                }
                int texture = value.Textures[i];
                int[] validTextures = GetValidClothingTextures(ped, i, drawable);
                if (!PickerValueRules.Contains(validTextures, texture))
                    texture = validTextures.Length == 0 ? 0 : validTextures[0];
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, i, drawable, texture, value.Palettes[i]);
            }
            int hair = value.Hair;
            int hairCount = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped, 2);
            if (hair < 0 || hair >= hairCount || !IsValidHairDrawable(ped, hair))
            {
                int[] validHair = GetValidHairDrawables(ped, value.Female);
                hair = validHair.Length == 0 ? -1 : validHair[0];
            }
            if (hair >= 0) Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, 2, hair, 0, 0);
            Function.Call(Hash.SET_PED_HAIR_TINT, ped, value.HairColor, value.HairHighlight);
            Function.Call(Hash.SET_HEAD_BLEND_EYE_COLOR, ped, value.EyeColor);
            foreach (int i in new[] { 0, 1, 2, 6, 7 })
            {
                int drawable = value.Props[i];
                int[] validDrawables = GetValidPropDrawables(ped, i);
                if (!PickerValueRules.Contains(validDrawables, drawable)) drawable = -1;
                if (drawable < 0)
                    Function.Call(Hash.CLEAR_PED_PROP, ped, i);
                else
                {
                    int texture = value.PropTextures[i];
                    int[] validTextures = GetValidPropTextures(ped, i, drawable);
                    if (!PickerValueRules.Contains(validTextures, texture))
                        texture = validTextures.Length == 0 ? 0 : validTextures[0];
                    Function.Call(Hash.SET_PED_PROP_INDEX, ped, i, drawable, texture, true);
                }
            }
            if (rebuildHeadBlend) Function.Call(Hash.FINALIZE_HEAD_BLEND, ped);
            // Only tintable overlay slots accept a tint; tinting the rest forces palette zero (green).
            int[] tintTypes = { 0, 1, 1, 0, 1, 2, 0, 0, 2, 0, 1, 0, 0 };
            for (int i = 0; i < tintTypes.Length; i++)
                if (tintTypes[i] != 0)
                    Function.Call(Hash.SET_PED_HEAD_OVERLAY_TINT, ped, i, tintTypes[i], value.OverlayColors[i], value.OverlayColors[i]);
        }
    }
}
