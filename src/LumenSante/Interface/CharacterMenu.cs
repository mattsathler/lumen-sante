using System;
using System.Collections.Generic;
using GTA.Native;

namespace LumenSante.Interface
{
    internal sealed class CharacterMenu
    {
        internal sealed class Row
        {
            internal string Label, Value;
            internal Action Select;
            internal Action<int> Adjust;
        }
        private int selected;
        internal void Reset() => selected = 0;
        internal void Show(string subtitle, List<Row> rows, string help)
        {
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 2);
            if (rows.Count == 0) return;
            selected = Math.Max(0, Math.Min(selected, rows.Count - 1));
            if (Pressed(188)) selected = (selected + rows.Count - 1) % rows.Count;
            if (Pressed(187)) selected = (selected + 1) % rows.Count;
            int start = Math.Max(0, selected - 8), count = Math.Min(10, rows.Count - start);
            Rect(.195f, .145f, .33f, .09f, 140, 22, 38, 245);
            Text("LUMEN SANTÉ", .045f, .108f, .52f);
            Text(subtitle, .045f, .16f, .31f);
            for (int i = 0; i < count; i++)
            {
                int index = start + i;
                float y = .205f + i * .037f;
                Rect(.195f, y + .012f, .33f, .036f, index == selected ? 142 : 15, index == selected ? 30 : 16, index == selected ? 44 : 20, 235);
                Text(rows[index].Label, .045f, y, .30f);
                if (!string.IsNullOrEmpty(rows[index].Value)) Text(rows[index].Value, .235f, y, .28f);
            }
            Text((selected + 1) + "/" + rows.Count + "   ↑↓ navegar   ←→ alterar   Enter confirmar", .04f, .61f, .25f);
            Text(help, .04f, .65f, .27f);
            var row = rows[selected];
            if (Pressed(189)) row.Adjust?.Invoke(-1);
            else if (Pressed(190)) row.Adjust?.Invoke(1);
            else if (Pressed(201)) row.Select?.Invoke();
        }
        internal static bool Back => Pressed(202);
        private static bool Pressed(int control) => Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, control);
        private static void Rect(float x, float y, float width, float height, int r, int g, int b, int alpha) =>
            Function.Call(Hash.DRAW_RECT, x, y, width, height, r, g, b, alpha, false);
        private static void Text(string value, float x, float y, float scale)
        {
            Function.Call(Hash.SET_TEXT_FONT, 0);
            Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
            Function.Call(Hash.SET_TEXT_COLOUR, 255, 255, 255, 255);
            Function.Call(Hash.SET_TEXT_WRAP, 0f, .98f);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, value);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
        }
    }
}
