using System;
using System.Collections.Generic;

namespace LumenSante.Interface
{
    internal class CharacterMenuEntry
    {
        internal string Label, Value, Icon = "face";
        internal Action Select;
        internal Action<int> Adjust;
        internal bool NumericInput;
        internal bool Slider;
        internal float Number, Minimum, Maximum;
        internal bool Destructive;
        internal bool Complete;
        internal string MinimumLabel, MaximumLabel;
    }

    // Pixel-like design coordinates shared by the game renderer and the offline visual preview.
    internal abstract class CharacterMenuCanvas
    {
        internal abstract void Box(float x, float y, float width, float height, float radius, uint top, uint bottom, uint border = 0);
        internal abstract void Text(string text, float x, float y, float size, float width, uint color = 0xFFFFFFFF);
        internal abstract void Icon(string name, float x, float y, float size);
        internal abstract void Logo(float x, float y, float width, float height);
        internal virtual void Badge(string icon, float x, float y, float width, float height, uint tint, bool circle = false)
        {
            Box(x, y, width, height, circle ? height / 2 : 14, 0x883A3941, 0x88202028, 0x506A6871);
            Icon(icon, x + 11, y + 9, Math.Min(width - 22, height - 17), tint);
        }
        internal virtual void Icon(string name, float x, float y, float size, uint tint) { Icon(name, x, y, size); }
        internal virtual void Selector(string value, float x, float y, float width, float height)
        {
            Box(x, y, width, height, 0, 0xE02B2B33, 0xE01A1A22, 0xFF74727A);
            Icon("chevron_left", x + 10, y + 12, 25);
            Text(value, x + 47, y + 8, 26, width - 100);
            Icon("chevron_right", x + width - 41, y + 12, 25);
        }
        internal virtual void Slider(float fraction, float x, float y, float width, float height)
        {
            Box(x, y + height / 2 - 4, width, 8, 0, 0xFF48474F, 0xFF48474F);
            Box(x, y + height / 2 - 4, Math.Max(1, width * fraction), 8, 0, 0xFFED1C24, 0xFFED1C24);
        }
        internal virtual void Key(string text, string icon, float x, float y, float width, uint top, uint bottom)
        {
            Box(x, y, width, 48, 0, top, bottom);
            Text(text, x + 12, y + 12, 22, width - 24);
        }
    }

    internal static class CharacterMenuLayout
    {
        private const uint Red = 0xED1C24;
        private const uint Edge = 0xFFEF5860;
        private const uint White = 0xFFFFFFFF;
        private const uint Muted = 0xFFCACAD0;

        internal static void Draw(CharacterMenuCanvas c, string title, IReadOnlyList<CharacterMenuEntry> rows, int selected, int start, int count)
        {
            // A small logo on the scene itself, without the old opaque branding block.
            c.Logo(20, 0, 270, 120);
            c.Box(315, 96, 775, 1, 0, 0x557F7F85, 0x557F7F85);
            bool complete = rows[selected].Complete;
            uint accentTop = complete ? 0xFF167D72 : 0xF0000000 | Red;
            uint accentBottom = complete ? 0xFF09584F : 0xE5841017;
            c.Box(0, 135, 1100, 102, 0, accentTop, accentBottom, complete ? 0xFF5FE1BE : Edge);
            c.Badge(title == "Novo Médico" ? "person_add" : title == "Editar Médico" ? "edit" : complete ? "check_circle" : "people", 35, 156, 59, 59, White, true);
            c.Text(title, 122, 164, 35, 910);

            const float panelY = 259, rowHeight = 67;
            float panelHeight = count * rowHeight + 16;
            c.Box(0, panelY, 1100, panelHeight, 20, 0xE91C1C23, 0xED101015, 0xFF6A686F);
            for (int i = 0; i < count; i++)
            {
                int index = start + i;
                var row = rows[index];
                float y = panelY + 8 + i * rowHeight;
                bool active = index == selected;
                if (active) c.Box(15, y + 2, 1070, 63, 0, accentTop, accentBottom, complete ? 0xFF5FE1BE : Edge);
                else if (i > 0) c.Box(17, y, 1066, 1, 0, 0x506B6971, 0x506B6971);
                c.Badge(row.Icon ?? "face", 32, y + 8, 56, 51, row.Destructive ? 0xFFFFB454 : row.Complete ? 0xFF63E4C0 : White);
                float labelWidth = row.Slider ? 390 : 590;
                c.Text(row.Label, 121, y + 17, 27, labelWidth);
                if (row.Slider)
                {
                    float fraction = row.Maximum <= row.Minimum ? 0 : Math.Max(0, Math.Min(1, (row.Number - row.Minimum) / (row.Maximum - row.Minimum)));
                    bool ends = row.MinimumLabel != null || row.MaximumLabel != null;
                    if (row.MinimumLabel != null) c.Text(row.MinimumLabel, 526, y + 21, 19, 75, Muted);
                    c.Slider(fraction, ends ? 610 : 570, y + 16, ends ? 355 : 470, 34);
                    if (row.MaximumLabel != null) c.Text(row.MaximumLabel, 988, y + 21, 19, 80, Muted);
                }
                else if (!string.IsNullOrEmpty(row.Value))
                {
                    // Keep the existing left/right selector, inside the reference's rounded field.
                    c.Selector(row.Value, 744, y + 9, 324, 49);
                }
            }

            float footer = panelY + panelHeight + 45;
            c.Key((selected + 1) + " / " + rows.Count, "pages", 7, footer + 3, 178, accentTop, accentBottom);
            c.Box(207, footer + 5, 1, 44, 0, 0xFFAAAAAF, 0xFFAAAAAF);
            c.Icon("unfold_more", 225, footer + 15, 25);
            c.Text("Navegar", 258, footer + 17, 20, 86);
            c.Icon("chevron_left", 357, footer + 16, 24);
            c.Icon("chevron_right", 378, footer + 16, 24);
            c.Text("Alterar", 412, footer + 17, 20, 79);
            c.Key("Enter", "check", 505, footer + 4, 125, accentTop, accentBottom);
            c.Text(rows[selected].NumericInput ? "Digitar ID" : "Confirmar", 640, footer + 17, 20, 96);
            c.Box(747, footer + 5, 1, 44, 0, 0xFFAAAAAF, 0xFFAAAAAF);
            c.Key("Esc", null, 765, footer + 6, 58, 0xED303039, 0xED1B1B23);
            c.Text("Voltar ou cancelar", 837, footer + 17, 20, 252);
        }
    }
}

