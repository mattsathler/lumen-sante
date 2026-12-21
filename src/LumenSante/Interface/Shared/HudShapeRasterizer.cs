using System;

namespace LumenSante.Interface
{
    // Reserve room for the game/other HUDs; never exhaust the native rectangle list.
    internal sealed class HudShapeBudget : CharacterMenuCanvas
    {
        internal const int MaximumRectangles = 320;
        private int flat, curved;
        internal int Bands { get { return Math.Max(1, Math.Min(64, (MaximumRectangles - flat) / Math.Max(1, curved))); } }
        internal void Reset() { flat = 0; curved = 0; }
        internal override void Box(float x, float y, float width, float height, float radius, uint top, uint bottom, uint border = 0)
        {
            if (width <= 0 || height <= 0) return;
            Count(radius, top, bottom);
            if (border != 0) Count(Math.Max(0, radius - 1), top, bottom);
        }
        private void Count(float radius, uint top, uint bottom)
        {
            if (radius == 0 && top == bottom) flat++;
            else curved++;
        }
        internal override void Text(string text, float x, float y, float size, float width, uint color = 0xFFFFFFFF) { }
        internal override void Icon(string name, float x, float y, float size) { }
        internal override void Logo(float x, float y, float width, float height) { }
        internal override void Badge(string icon, float x, float y, float width, float height, uint tint, bool circle = false) { }
        internal override void Selector(string value, float x, float y, float width, float height) { }
        internal override void Slider(float fraction, float x, float y, float width, float height) { }
        internal override void Key(string text, string icon, float x, float y, float width, uint top, uint bottom) { }
    }

    internal static class HudShapeRasterizer
    {
        internal static void Fill(float x, float y, float width, float height, float radius, uint top, uint bottom,
            int bands, Action<float, float, float, float, uint> rectangle)
        {
            radius = Math.Min(radius, Math.Min(width, height) / 2);
            int steps = radius == 0 && top == bottom ? 1 : Math.Max(1, bands);
            for (int i = 0; i < steps; i++)
            {
                // Fixed iterations, with exact endpoints: no float-progress loop and no discarded tail.
                float first = Boundary(i, steps, height, radius), last = Boundary(i + 1, steps, height, radius);
                float middle = (first + last) / 2;
                float edge = Math.Min(middle, height - middle);
                float inset = edge < radius ? radius - (float)Math.Sqrt(radius * radius - (radius - edge) * (radius - edge)) : 0;
                rectangle(x + inset, y + first, width - 2 * inset, last - first, Mix(top, bottom, middle / height));
            }
        }

        private static float Boundary(int i, int steps, float height, float radius)
        {
            if (i == 0) return 0;
            if (i == steps) return height;
            if (steps < 3 || radius <= 0) return height * i / steps;
            float cap = Math.Min(radius, height / 3);
            return cap + (height - 2 * cap) * (i - 1) / (steps - 2);
        }

        private static uint Mix(uint a, uint b, float t)
        {
            uint result = 0;
            for (int shift = 0; shift <= 24; shift += 8)
            {
                float left = (a >> shift) & 255, right = (b >> shift) & 255;
                result |= (uint)(left + (right - left) * t) << shift;
            }
            return result;
        }
    }
}
