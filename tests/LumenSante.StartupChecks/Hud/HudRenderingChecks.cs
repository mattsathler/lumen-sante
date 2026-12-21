using System;
using System.Collections.Generic;
using LumenSante.Interface;

internal static partial class Program
{
    private static void HudRendering()
    {
        foreach (int rowCount in new[] { 5, 9, 10 })
        {
            var rows = new List<CharacterMenuEntry>();
            for (int i = 0; i < rowCount; i++) rows.Add(new CharacterMenuEntry
            {
                Label = "Intensidade", Value = "0.50", Slider = true,
                Number = i % 3 == 0 ? 0 : i % 3 == 1 ? .5f : 1, Minimum = 0, Maximum = 1
            });
            bool valid = true;
            int largest = 0;
            for (int selected = 0; selected < rowCount; selected++)
            {
                var budget = new HudShapeBudget();
                CharacterMenuLayout.Draw(budget, "Editar Médico", rows, selected, 0, rowCount);
                var canvas = new HudRasterCheckCanvas(budget.Bands);
                CharacterMenuLayout.Draw(canvas, "Editar Médico", rows, selected, 0, rowCount);
                valid &= canvas.Valid;
                largest = Math.Max(largest, canvas.Rectangles);
            }
            Assert(valid && largest <= HudShapeBudget.MaximumRectangles,
                rowCount + " selected-slider rows render complete shapes within " + HudShapeBudget.MaximumRectangles + " rectangles (max " + largest + ")");
        }
    }

    private sealed class HudRasterCheckCanvas : CharacterMenuCanvas
    {
        private readonly int bands;
        internal int Rectangles;
        internal bool Valid = true;
        internal HudRasterCheckCanvas(int bands) { this.bands = bands; }
        internal override void Box(float x, float y, float width, float height, float radius, uint top, uint bottom, uint border = 0)
        {
            if (border != 0)
            {
                Fill(x, y, width, height, radius, border, border);
                Fill(x + 1, y + 1, width - 2, height - 2, Math.Max(0, radius - 1), top, bottom);
            }
            else Fill(x, y, width, height, radius, top, bottom);
        }
        private void Fill(float x, float y, float width, float height, float radius, uint top, uint bottom)
        {
            float end = y;
            HudShapeRasterizer.Fill(x, y, width, height, radius, top, bottom, bands, (left, first, w, h, color) =>
            {
                Valid &= w > 0 && h > 0 && !float.IsNaN(w) && !float.IsNaN(h) && Math.Abs(first - end) < .001f;
                end = first + h;
                Rectangles++;
            });
            Valid &= Math.Abs(end - y - height) < .001f;
        }
        internal override void Text(string text, float x, float y, float size, float width, uint color = 0xFFFFFFFF) { }
        internal override void Icon(string name, float x, float y, float size) { }
        internal override void Logo(float x, float y, float width, float height) { }
        internal override void Badge(string icon, float x, float y, float width, float height, uint tint, bool circle = false) { }
        internal override void Selector(string value, float x, float y, float width, float height) { }
        internal override void Slider(float fraction, float x, float y, float width, float height) { }
        internal override void Key(string text, string icon, float x, float y, float width, uint top, uint bottom) { }
    }
}
