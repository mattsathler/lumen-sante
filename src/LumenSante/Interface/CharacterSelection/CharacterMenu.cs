using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using LemonUI.Elements;
using GTA.Native;
using LemonUI.Menus;

namespace LumenSante.Interface
{
    internal sealed class CharacterMenu
    {
        internal sealed class Row
        {
            internal string Label, Value, Description;
            internal Action Select;
            internal Action<int> Adjust;
            internal bool NumericInput, Slider;
            internal string Icon;
            internal MenuTone Tone;
            internal float Number, Minimum, Maximum;
            internal int[] Options;
            internal string[] Choices;
        }

        private sealed class CreatorBanner : ScaledRectangle
        {
            private readonly ScaledRectangle rule = new ScaledRectangle(PointF.Empty, SizeF.Empty)
                { Color = Color.FromArgb(84, 174, 218) };

            internal CreatorBanner() : base(PointF.Empty, new SizeF(408, 94))
            {
                Color = Color.FromArgb(240, 9, 27, 45);
            }

            public override void Draw()
            {
                base.Draw();
                rule.Position = new PointF(Position.X, Position.Y + Size.Height - 4);
                rule.Size = new SizeF(Size.Width, 4);
                rule.Draw();
            }
        }

        private readonly bool creator;
        private readonly MenuHost host;
        private readonly NativeMenu menu;
        private List<Row> current;
        private Action pending;
        private bool reset = true, back;

        internal CharacterMenu(MenuHost host, string title, bool creator = false)
        {
            this.host = host;
            this.creator = creator;
            menu = host.Register(title, title);
            if (creator)
            {
                menu.Width = 408;
                menu.Banner = new CreatorBanner();
                menu.BannerText.Font = GTA.UI.Font.ChaletComprimeCologne;
                menu.BannerText.Scale = .88f;
                menu.BannerText.Shadow = true;
                menu.ItemCount = CountVisibility.Auto;
                menu.MaxItems = 9;
            }
            menu.Closed += (sender, args) => { if (host.Processing) back = true; };
        }

        private int startIndex;
        internal int SelectedIndex => current == null ? 0 : Math.Max(0, menu.SelectedIndex);

        internal void Reset(int index = 0)
        {
            startIndex = index;
            reset = true;
            pending = null;
            back = false;
        }

        internal void Release()
        {
            Reset();
            current = null;
            menu.Visible = false;
            menu.Clear();
        }

        internal static bool Back => Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 202);

        // Execute in the owner's update so callbacks can change pages or start a keyboard safely.
        internal void HandleInput(Action goBack)
        {
            var action = back ? goBack : pending;
            back = false;
            pending = null;
            action?.Invoke();
        }

        internal void Show(string subtitle, List<Row> rows)
        {
            if (rows.Count == 0) return;
            bool rebuild = reset || current == null || current.Count != rows.Count;
            for (int i = 0; !rebuild && i < rows.Count; i++)
            {
                var a = current[i];
                var b = rows[i];
                rebuild = a.Icon != b.Icon || a.Tone != b.Tone || a.Label != b.Label || a.Value != b.Value || a.Maximum != b.Maximum ||
                    a.Minimum != b.Minimum || a.NumericInput != b.NumericInput ||
                    !(a.Options ?? Array.Empty<int>()).SequenceEqual(b.Options ?? Array.Empty<int>());
            }
            current = rows;
            if (rebuild)
            {
                int index = Math.Min(reset ? startIndex : SelectedIndex, rows.Count - 1);
                reset = false;
                menu.Clear();
                menu.Name = creator ? "~b~" + subtitle.ToUpperInvariant() : subtitle;
                for (int i = 0; i < rows.Count; i++) menu.Add(Create(i, rows[i]));
                menu.SelectedIndex = index;
            }
            host.Present(menu);
        }

        private NativeItem Create(int index, Row row)
        {
            int limit = row.Slider ? 16 : row.Value != null ? 21 : 30;
            string title = row.Label.Length > limit ? row.Label.Substring(0, limit - 3) + "..." : row.Label;
            string help = row.Description ?? (row.Label + (row.Value == null ? "" : "  " + row.Value));
            if (row.NumericInput) help += "  Select to enter an ID.";
            NativeItem item;
            if (row.Slider && row.Maximum > row.Minimum)
            {
                float step = row.NumericInput ? 1f : .05f;
                int max = (int)Math.Round((row.Maximum - row.Minimum) / step);
                int start = Math.Max(0, Math.Min(max, (int)Math.Round((row.Number - row.Minimum) / step)));
                var slider = new NativeSliderItem(title, help, max, start);
                slider.ValueChanged += (sender, args) =>
                {
                    int delta = slider.Value - start;
                    if (delta != 0) pending = () => current[index].Adjust(delta);
                };
                item = slider;
            }
            else if (row.Adjust != null && !row.Slider)
            {
                var choices = row.Choices ?? (row.Options ??
                    Enumerable.Range((int)row.Minimum, Math.Max(1, (int)(row.Maximum - row.Minimum + 1))).ToArray())
                    .Select(n => n < 0 ? "None" : n.ToString()).ToArray();
                int start = Array.IndexOf(choices, row.Value);
                if (start < 0)
                {
                    choices = new[] { row.Value }.Concat(choices).ToArray();
                    start = 0;
                }
                var list = new NativeListItem<string>(title, help, choices) { SelectedIndex = start };
                list.ItemChanged += (sender, args) =>
                {
                    int delta = list.SelectedIndex - start;
                    if (delta != 0) pending = () => current[index].Adjust(delta);
                };
                item = list;
            }
            else item = new NativeItem(title, help) { AltTitle = row.Value ?? "", Enabled = row.Select != null };
            host.Icons.Apply(item, row.Icon, row.Tone);
            if (row.Select != null)
                item.Activated += (sender, args) => pending = current[index].Select;
            return item;
        }
    }
}
