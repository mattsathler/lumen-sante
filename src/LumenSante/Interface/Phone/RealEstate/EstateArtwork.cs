using System;
using System.Drawing;
using System.Drawing.Text;
using System.Drawing.Drawing2D;
using LumenSante.Apps;

namespace LumenSante.Interface
{
    internal static class EstateArtwork
    {
        internal static readonly Color Ink = Color.FromArgb(10, 41, 54);
        internal static readonly Color Teal = Color.FromArgb(0, 108, 100);
        static readonly Color Gold = Color.FromArgb(255, 207, 130);
        static readonly Color Muted = Color.FromArgb(74, 94, 106);
        static readonly Color Paper = Color.FromArgb(242, 246, 247);

        internal static Bitmap Icon()
        {
            var image = new Bitmap(128,128);
            using (var g = Graphics.FromImage(image))
            using (var pen = new Pen(Gold,9))
            {
                g.Clear(Ink);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawLines(pen,new[]{new Point(14,64),new Point(64,22),new Point(114,64)});
                g.DrawLines(pen,new[]{new Point(30,60),new Point(30,101),new Point(98,101),new Point(98,60)});
                g.FillRectangle(Brushes.White,55,70,18,33);
            }
            return image;
        }
        static void Box(Graphics g, Rectangle bounds, Color color, int radius)
        {
            using (var path = PhoneFrameArtwork.Rounded(bounds, radius))
            using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
        }

        static void Label(Graphics g, string text, Rectangle bounds, int size, Color color,
            StringAlignment align = StringAlignment.Near, string face = "Segoe UI Semibold", bool wrap = false)
        {
            using (var font = new Font(face, size, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat {
                Alignment = align, LineAlignment = StringAlignment.Center,
                FormatFlags = wrap ? 0 : StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(text, font, brush, bounds, format);
        }

        static void Navigation(Graphics g, bool portfolio)
        {
            using (var brush = new SolidBrush(Ink)) g.FillRectangle(brush, 0, EstateView.NavTop, 360, 100);
            for (int i = 0; i < 2; i++)
            {
                int x = 90 + 180 * i;
                bool active = portfolio == (i == 1);
                Color color = active ? Gold : Color.White;
                using (var pen = new Pen(color, 2) { LineJoin = LineJoin.Round, EndCap = LineCap.Round })
                {
                    if (i == 0)
                    {
                        g.DrawEllipse(pen, x - 10, 617, 16, 16);
                        g.DrawLine(pen, x + 4, 631, x + 10, 637);
                    }
                    else
                    {
                        g.DrawLines(pen, new[] {new Point(x-11,627),new Point(x,617),new Point(x+11,627)});
                        g.DrawLines(pen, new[] {new Point(x-8,624),new Point(x-8,636),new Point(x+8,636),new Point(x+8,624)});
                        g.DrawLine(pen, x, 636, x, 629);
                    }
                }
                Label(g, i == 0 ? "For sale" : "Portfolio", new Rectangle(x-80,641,160,25), 14, color, StringAlignment.Center);
                if (active) Box(g, new Rectangle(x-13,669,26,3), Gold, 1);
            }
        }

        static void Banner(Graphics g, EstateView view)
        {
            var bounds = new Rectangle(0, 97, 360, 184);
            bool loaded = false;
            if (view.Offer.ImagePath != null)
            {
                try
                {
                    using (var photo = Image.FromFile(view.Offer.ImagePath))
                    {
                        float scale = Math.Max(360f/photo.Width, 184f/photo.Height);
                        float w = 360/scale, h = 184/scale;
                        g.DrawImage(photo, bounds, (photo.Width-w)/2, (photo.Height-h)/2, w, h, GraphicsUnit.Pixel);
                        loaded = true;
                    }
                }
                catch (Exception error) when (error is System.IO.IOException || error is ArgumentException ||
                    error is OutOfMemoryException || error is UnauthorizedAccessException) { }
            }
            if (!loaded) EstateLandscape.Draw(g, bounds, view.Offer.Id);
            if (view.Count < 2) return;
            void Arrow(Rectangle rect, int direction)
            {
                int x = rect.X + rect.Width/2, y = rect.Y + rect.Height/2;
                Box(g, new Rectangle(x-17,y-17,34,34), Color.FromArgb(195,Ink), 17);
                using (var pen = new Pen(Color.White, 2.3f) { LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] {new Point(x-direction*3,y-6),new Point(x+direction*3,y),new Point(x-direction*3,y+6)});
            }
            Arrow(EstateView.Previous, -1);
            Arrow(EstateView.Next, 1);
            var counter = new Rectangle(274,238,66,26);
            Box(g, counter, Color.FromArgb(210,Ink), 13);
            Label(g, $"{view.Index+1} / {view.Count}", counter, 14, Color.White, StringAlignment.Center);
        }

        static void Listing(Graphics g, EstateView v)
        {
            var o = v.Offer;
            Banner(g, v);
            Label(g, o.Region.ToUpperInvariant(), new Rectangle(16,292,185,24), 13, Teal);
            Label(g, o.Type, new Rectangle(198,292,146,24), 14, Muted, StringAlignment.Far);
            Label(g, o.Home.Name, new Rectangle(15,317,330,34), 22, Ink);
            Label(g, o.Description, new Rectangle(16,351,328,43), 15, Muted, face:"Segoe UI", wrap:true);

            Box(g, new Rectangle(18,404,324,120), Color.White, 15);
            Box(g, new Rectangle(18,417,4,49), Teal, 2);
            Label(g, v.Portfolio ? "Resale value" : "Asking price", new Rectangle(30,412,290,22), 14, Muted);
            Label(g, EstateView.Money(v.Amount), new Rectangle(28,432,300,38), 28, Ink);
            using (var line = new Pen(Paper, 2)) g.DrawLine(line,32,477,328,477);
            if (v.Portfolio)
            {
                Label(g, v.Principal ? "Primary home" : "Set as primary home", new Rectangle(30,480,245,44), 15, Ink);
                Box(g, new Rectangle(283,490,44,24), v.Principal ? Teal : Color.FromArgb(148,164,173), 12);
                g.FillEllipse(Brushes.White, v.Principal ? 306 : 286, 493, 18, 18);
            }
            else
            {
                Label(g, "Maze Bank balance", new Rectangle(30,480,159,44), 15, Muted);
                Label(g, EstateView.Money(v.Balance), new Rectangle(187,480,142,44), 16,
                    v.Balance < v.Amount ? Color.Firebrick : Ink, StringAlignment.Far);
            }
            Box(g, EstateView.Trade, v.Portfolio ? Ink : Teal, 13);
            Label(g, v.Portfolio ? "Sell property" : "Buy property", EstateView.Trade, 18, Color.White, StringAlignment.Center);
        }

        internal static Bitmap Render(EstateView view, Image logo=null)
        {
            var image = new Bitmap(512,1024);
            using (var g = Graphics.FromImage(image))
            using (var screen = PhoneFrameArtwork.Screen())
            {
                g.ScaleTransform(image.Width/360f, image.Height/700f);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.SetClip(screen);
                using (var paper = new SolidBrush(Paper)) g.FillRectangle(paper,0,0,360,700);
                using (var header = new SolidBrush(Ink)) g.FillRectangle(header,0,0,360,98);
                if (logo!=null) g.DrawImage(logo,new Rectangle(84,33,192,64));
                else
                {
                    using (var icon = Icon()) g.DrawImage(icon,73,45,40,40);
                    Label(g, "LS Real Estate", new Rectangle(117,42,219,46), 23, Color.White);
                }
                PhoneFrameArtwork.DrawIsland(g);
                if (view.Offer != null) Listing(g, view);
                else
                {
                    Label(g, view.Portfolio ? "No homes yet" : "No listings available",
                        new Rectangle(15,289,330,40), 23, Ink, StringAlignment.Center);
                    Label(g, view.Portfolio ? "Your purchases will appear here." : "Check your portfolio for homes you own.",
                        new Rectangle(25,333,310,54), 16, Muted, StringAlignment.Center, "Segoe UI", true);
                }
                Navigation(g,view.Portfolio);
            }
            return image;
        }
    }
}
