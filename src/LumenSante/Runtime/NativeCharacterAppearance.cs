using GTA;
using GTA.Native;
using LumenSante.Characters;

namespace LumenSante.Runtime
{
    internal static class NativeCharacterAppearance
    {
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
                if (drawable >= Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped, i)) continue;
                int texture = value.Textures[i];
                if (texture >= Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped, i, drawable)) texture = 0;
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, i, drawable, texture, 0);
            }
            int hair = value.Hair;
            if (hair >= Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped, 2)) hair = 0;
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, 2, hair, 0, 0);
            Function.Call(Hash.SET_PED_HAIR_TINT, ped, value.HairColor, value.HairHighlight);
            Function.Call(Hash.SET_HEAD_BLEND_EYE_COLOR, ped, value.EyeColor);
            foreach (int i in new[] { 0, 1, 2, 6, 7 })
            {
                int drawable = value.Props[i];
                if (drawable < 0 || drawable >= Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, ped, i))
                    Function.Call(Hash.CLEAR_PED_PROP, ped, i);
                else
                {
                    int texture = value.PropTextures[i];
                    if (texture >= Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped, i, drawable)) texture = 0;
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
