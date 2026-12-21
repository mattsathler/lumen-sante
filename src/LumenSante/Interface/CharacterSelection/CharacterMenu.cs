using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using GTA.UI;
using GTA.Native;

namespace LumenSante.Interface
{
    internal sealed class CharacterMenu
    {
        internal sealed class Row : CharacterMenuEntry { }
        private int selected;
        private readonly GameCanvas canvas;
        private readonly HudShapeBudget budget = new HudShapeBudget();
        internal CharacterMenu(string directory, Action<string> log) => canvas = new GameCanvas(directory, log);
        internal void Reset() => selected = 0;
        internal void Show(string subtitle, List<Row> rows, string help)
        {
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 2);
            if (rows.Count == 0) return;
            selected = Math.Max(0, Math.Min(selected, rows.Count - 1));
            if (Pressed(188)) selected = (selected + rows.Count - 1) % rows.Count;
            if (Pressed(187)) selected = (selected + 1) % rows.Count;
            int start = Math.Min(Math.Max(0, selected - 8), Math.Max(0, rows.Count - 10));
            budget.Reset();
            CharacterMenuLayout.Draw(budget, subtitle, rows, selected, start, Math.Min(10, rows.Count - start));
            canvas.Begin(budget.Bands);
            CharacterMenuLayout.Draw(canvas, subtitle, rows, selected, start, Math.Min(10, rows.Count - start));
            var row = rows[selected];
            if (Pressed(189)) row.Adjust?.Invoke(-1);
            else if (Pressed(190)) row.Adjust?.Invoke(1);
            else if (Pressed(201)) row.Select?.Invoke();
        }
        internal static bool Back => Pressed(202);
        private static bool Pressed(int control) => Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, control);

        private sealed class GameCanvas : CharacterMenuCanvas
        {
            private readonly Dictionary<string, CustomSprite> images = new Dictionary<string, CustomSprite>();
            private readonly HashSet<string> unavailable = new HashSet<string>();
            private readonly Dictionary<string, string> badges = new Dictionary<string, string>();
            private readonly Dictionary<string, string> controls = new Dictionary<string, string>();
            private readonly string assetDirectory;
            private readonly string textureCache;
            private readonly Action<string> log;
            private float unitX, unitY;
            private int shapeBands, rectangles;
            internal GameCanvas(string directory, Action<string> log)
            {
                assetDirectory = Path.Combine(directory, "assets");
                textureCache = Path.Combine(directory, "cache", "hud-textures");
                this.log = log;
            }
            internal void Begin(int bands)
            {
                shapeBands = bands;
                rectangles = 0;
                var resolution = Screen.Resolution;
                float aspect = (float)resolution.Width / resolution.Height;
                // Fit the whole ten-row design vertically, including on narrower displays.
                unitY = Math.Min(.36f / 1100f * aspect, .90f / 1100f);
                unitX = unitY / aspect;
            }
            internal override void Box(float x, float y, float width, float height, float radius, uint top, uint bottom, uint border = 0)
            {
                if (width <= 0 || height <= 0) return;
                // Large surfaces have a single clean outline; rounded badges use antialiased PNGs.
                if (width >= 400) radius = 0;
                if (border != 0)
                {
                    Fill(x, y, width, height, radius, border, border);
                    // Native rectangles blend rather than replace: an opaque inner fill prevents
                    // the light border backing from leaking through as a solid white badge.
                    Fill(x + 1, y + 1, width - 2, height - 2, Math.Max(0, radius - 1), top | 0xFF000000, bottom | 0xFF000000);
                }
                else Fill(x, y, width, height, radius, top, bottom);
            }
            private void Fill(float x, float y, float width, float height, float radius, uint top, uint bottom)
            {
                HudShapeRasterizer.Fill(x, y, width, height, radius, top, bottom, shapeBands, Rect);
            }
            private void Rect(float x, float y, float width, float height, uint color)
            {
                if (++rectangles > HudShapeBudget.MaximumRectangles)
                    throw new InvalidOperationException("HUD rectangle budget exceeded.");
                Function.Call(Hash.DRAW_RECT, .03f + (x + width / 2) * unitX, .025f + (y + height / 2) * unitY,
                    width * unitX, height * unitY, (color >> 16) & 255, (color >> 8) & 255, color & 255, color >> 24, false);
            }

            internal override void Text(string value, float x, float y, float size, float width, uint color = 0xFFFFFFFF)
            {
                float scale = size * unitY * 720f / 38f;
                Function.Call(Hash.SET_TEXT_FONT, 0);
                Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
                Function.Call(Hash.BEGIN_TEXT_COMMAND_GET_SCREEN_WIDTH_OF_DISPLAY_TEXT, "STRING");
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, value);
                float measured = Function.Call<float>(Hash.END_TEXT_COMMAND_GET_SCREEN_WIDTH_OF_DISPLAY_TEXT, true);
                if (measured > width * unitX) scale *= width * unitX / measured;
                Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
                Function.Call(Hash.SET_TEXT_COLOUR, (color >> 16) & 255, (color >> 8) & 255, color & 255, color >> 24);
                Function.Call(Hash.SET_TEXT_WRAP, .03f + x * unitX, .03f + (x + width) * unitX);
                Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, value);
                Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, .03f + x * unitX, .025f + y * unitY, 0);
            }
            internal override void Icon(string name, float x, float y, float size) => Image(Path.Combine("material-icons", name + ".png"), x, y, size, size);
            internal override void Logo(float x, float y, float width, float height) => Image("logo.png", x, y, width, height, true);
            internal override void Selector(string value, float x, float y, float width, float height) =>
                Control("selector:" + value, () => HudControlFiles.Selector(value, textureCache), x, y, width, height);
            internal override void Slider(float fraction, float x, float y, float width, float height) =>
                Control("slider:" + width + ":" + Math.Round(fraction * 256), () => HudControlFiles.Slider(fraction, (int)width, textureCache), x, y, width, height);
            internal override void Key(string text, string icon, float x, float y, float width, uint top, uint bottom) =>
                Control("key:" + text + ":" + icon + ":" + width + ":" + top + ":" + bottom,
                    () => HudControlFiles.Key(text, icon, (int)width, top, bottom, textureCache), x, y, width, 48);
            private void Control(string key, Func<string> create, float x, float y, float width, float height)
            {
                if (!controls.TryGetValue(key, out string path)) { path = create(); controls.Add(key, path); }
                Image(path, x, y, width, height);
            }
            internal override void Badge(string icon, float x, float y, float width, float height, uint tint, bool circle = false)
            {
                string key = icon + ":" + tint + ":" + circle;
                if (!badges.TryGetValue(key, out string path))
                {
                    try
                    {
                        path = HudBadgeFiles.Prepare(Path.Combine(assetDirectory, "material-icons", icon + ".png"), textureCache, tint, circle);
                        badges.Add(key, path);
                    }
                    catch (Exception error) when (error is IOException || error is ArgumentException || error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException)
                    {
                        if (unavailable.Add(key)) log("HUD badge unavailable: " + key + ": " + error.Message);
                        return;
                    }
                }
                Image(path, x, y, width, height);
            }
            private void Image(string name, float x, float y, float width, float height, bool trim = false)
            {
                if (unavailable.Contains(name)) return;
                if (!images.TryGetValue(name, out var sprite))
                {
                    string path = Path.IsPathRooted(name) ? name : Path.Combine(assetDirectory, name);
                    if (!File.Exists(path))
                    {
                        unavailable.Add(name);
                        log("HUD asset missing: " + path);
                        return;
                    }
                    try
                    {
                        string safePath = HudTextureFiles.Prepare(path, textureCache, trim);
                        sprite = new CustomSprite(safePath, SizeF.Empty, PointF.Empty, Color.White);
                        images.Add(name, sprite);
                        log("HUD texture prepared (RGBA8, full POT canvas v2): " + name);
                    }
                    catch (Exception error) when (error is IOException || error is ArgumentException ||
                        error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException ||
                        error is OutOfMemoryException)
                    {
                        unavailable.Add(name);
                        log("HUD asset unavailable: " + path + ": " + error.Message);
                        return;
                    }
                }
                sprite.Position = new PointF((.03f + x * unitX) * 1280, (.025f + y * unitY) * 720);
                sprite.Size = new SizeF(width * unitX * 1280, height * unitY * 720);
                sprite.Draw();
            }
        }
    }
}
