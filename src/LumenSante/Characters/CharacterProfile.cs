using System;
using System.Linq;

namespace LumenSante.Characters
{
    public sealed class CharacterAppearance
    {
        public bool Female { get; set; }
        public int Father { get; set; }
        public int Mother { get; set; }
        public float ShapeMix { get; set; }
        public float SkinMix { get; set; }
        public int Hair { get; set; }
        public int HairColor { get; set; }
        public int HairHighlight { get; set; }
        public int EyeColor { get; set; }
        public float[] Features { get; set; }
        public int[] Overlays { get; set; }
        public float[] Opacity { get; set; }
        public int[] OverlayColors { get; set; }
        public int[] Clothing { get; set; }
        public int[] Textures { get; set; }
        internal int[] Palettes { get; set; } = new int[12];
        public int[] Props { get; set; }
        public int[] PropTextures { get; set; }

        public static CharacterAppearance Create(bool female = false) => new CharacterAppearance
        {
            Female = female, Mother = 21, ShapeMix = .5f, SkinMix = .5f,
            Features = new float[20], Overlays = Enumerable.Repeat(-1, 13).ToArray(),
            Opacity = Enumerable.Repeat(1f, 13).ToArray(), OverlayColors = new int[13],
            Clothing = new int[12], Textures = new int[12],
            Props = Enumerable.Repeat(-1, 8).ToArray(), PropTextures = new int[8]
        };

        internal bool CopyUniformFrom(CharacterAppearance source, Func<int, int, int> clothingTextures,
            Func<int, int, int> propTextures)
        {
            bool complete = true;
            void CopySlot(int slot, int drawable, int texture, int[] items, int[] textures,
                Func<int, int, int> textureCount, int[] palettes = null)
            {
                int count = drawable < 0 ? 1 : textureCount(slot, drawable);
                if (count <= 0)
                {
                    complete = false;
                    return;
                }
                if (palettes != null) palettes[slot] = source.Palettes[slot];
                items[slot] = drawable;
                textures[slot] = texture < count ? texture : 0;
                if (texture >= count) complete = false;
            }

            for (int slot = 1; slot < 12; slot++)
            {
                if (slot == 2) continue;
                CopySlot(slot, source.Clothing[slot], source.Textures[slot], Clothing, Textures, clothingTextures, Palettes);
            }
            foreach (int slot in new[] { 0, 1, 2, 6, 7 })
                CopySlot(slot, source.Props[slot], source.PropTextures[slot], Props, PropTextures, propTextures);
            return complete;
        }

        internal bool Valid() => Father >= 0 && Father <= 100 && Mother >= 0 && Mother <= 100 &&
            Unit(ShapeMix) && Unit(SkinMix) && Hair >= 0 && Hair <= 10000 && HairColor >= 0 && HairColor < 256 &&
            HairHighlight >= 0 && HairHighlight < 256 && EyeColor >= 0 && EyeColor < 256 &&
            Features != null && Features.Length == 20 && Features.All(x => !float.IsNaN(x) && x >= -1 && x <= 1) &&
            Overlays != null && Overlays.Length == 13 && Overlays.All(x => x >= -1 && x < 256) &&
            Opacity != null && Opacity.Length == 13 && Opacity.All(Unit) &&
            OverlayColors != null && OverlayColors.Length == 13 && OverlayColors.All(x => x >= 0 && x < 256) &&
            Clothing != null && Clothing.Length == 12 && Clothing.All(x => x >= 0 && x < 10000) &&
            Textures != null && Textures.Length == 12 && Textures.All(x => x >= 0 && x < 10000) &&
            Palettes != null && Palettes.Length == 12 && Palettes.All(x => x >= 0 && x <= 3) &&
            Props != null && Props.Length == 8 && Props.All(x => x >= -1 && x < 10000) &&
            PropTextures != null && PropTextures.Length == 8 && PropTextures.All(x => x >= 0 && x < 10000);

        private static bool Unit(float x) => !float.IsNaN(x) && x >= 0 && x <= 1;
    }

    public sealed class CharacterProfile
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public long CreatedUtcTicks { get; set; }
        public CharacterAppearance Appearance { get; set; }
        public CharacterLocation Spawn { get; set; }

        internal bool Valid() => Guid.TryParse(Id, out var parsed) && Id == parsed.ToString("N") &&
            !string.IsNullOrWhiteSpace(Name) && Name.Length <= 32 && !Name.Contains("~") &&
            !Name.Any(char.IsControl) && Appearance != null && Appearance.Valid() && Spawn != null && Spawn.IsValid;
        internal static CharacterProfile Create(CharacterLocation spawn) => new CharacterProfile
        {
            Id = Guid.NewGuid().ToString("N"), Name = "Novo médico", Appearance = CharacterAppearance.Create(), Spawn = spawn.Copy()
        };
    }
}
