using System.Drawing;
using System.Drawing.Drawing2D;

namespace LumenSante.Interface
{
    // Regional illustrations are used only when the listing has no facade photograph.
    internal static class EstateLandscape
    {
        internal static void Draw(Graphics g, Rectangle area, string id)
        {
            var state = g.Save();
            g.SetClip(area, CombineMode.Intersect);
            g.TranslateTransform(area.Left, area.Top);
            bool desert = id == "sandy", city = id == "bay", coast = id == "paleto";
            Color Sky(int rgb) => Color.FromArgb(unchecked((int)0xff000000) | rgb);
            void Shape(int color, params int[] xy)
            {
                var points = new Point[xy.Length/2];
                for (int i=0; i<points.Length; i++) points[i] = new Point(xy[2*i],xy[2*i+1]);
                using (var brush = new SolidBrush(Sky(color))) g.FillPolygon(brush,points);
            }
            void Rect(int color,int x,int y,int w,int h)
            {
                using (var brush = new SolidBrush(Sky(color))) g.FillRectangle(brush,x,y,w,h);
            }
            const int shadow = 0x163948, trees = 0x26585A, light = 0xFFE9BB;
            int top = desert ? 0xD77E65 : city ? 0x8870A6 : coast ? 0x488EAD : 0x62ACAE;
            int horizon = desert || city ? 0xFFCF8B : 0xFFEEBF;
            using (var sky = new LinearGradientBrush(new Rectangle(0,0,360,129), Sky(top),Sky(horizon),90f))
                g.FillRectangle(sky,0,0,360,129);
            using (var sun = new SolidBrush(Sky(0xFFF4CE))) g.FillEllipse(sun,233,23,54,54);
            Shape(0xFFF1CF,20,38,75,34,88,36,121,38);
            Shape(0xFFE5B4,200,56,259,54,287,50,348,56);
            Shape(desert ? 0xC46850 : city ? 0x805B75 : 0x689194,
                -2,64,36,76,91,31,117,53,131,49,172,85,218,63,250,84,325,48,362,65,362,132,-2,132);
            Shape(desert ? 0x9F5146 : 0x426F77,-2,85,38,66,80,83,114,68,176,101,235,85,283,92,363,59,363,140,-2,140);
            Rect(desert ? 0xE5A36E : city || coast ? 0x63A4A9 : 0xCFB562,0,112,361,74);
            if (city || coast)
            {
                for (int i=0;i<15;i++) Rect(light,(i*97)%360,116+i*3,12+i,1);
                if (city)
                {
                    for(int i=0;i<21;i++)
                    {
                        int x=i*18, y=36+(i*37)%59;
                        Rect(0x43536B,x,y,16,112-y);
                        for(int j=y+5;j<106;j+=9) Rect(0xFFBF89,x+4,j,6,2);
                    }
                }
                else Shape(trees,0,107,59,89,87,106,132,115,0,115);
            }
            else
            {
                for(int i=-6;i<=6;i++)
                    Shape(desert ? 0xC47B53 : 0x9D984B,175+13*i,112,181+13*i,112,212+67*i,184,175+67*i,184);
            }
            void Tree(int x,int y,int h)
            {
                for (int i=0;i<3;i++)
                {
                    int tip=y-h+i*h/5, width=h*(4+i)/30;
                    Shape(trees,x,tip,x-width,tip+h/2,x+width,tip+h/2);
                }
                Rect(trees,x-2,y-h/3,4,h/3);
            }
            if(!desert && !city)
                for(int i=0;i<6;i++) Tree(9+65*i,148,57+(i*43)%70);
            Shape(trees,0,144,79,131,216,134,360,155,360,184,0,184);
            Shape(0xD8AD80,153,148,191,148,262,184,99,184);
            int roof=desert ? 0x914F3F : coast ? shadow : 0xA14332;
            int wall=coast ? 0xB5DBD2 : 0xF6DAAF;
            int high=city ? 50 : 89;
            Rect(wall,91,high,132,60+(89-high));
            Rect(0xB98364,223,high,46,149-high);
            if (city || desert)
            {
                Rect(shadow,83,high-5,193,8);
                Rect(shadow,77,106,157,7);
                Rect(0xBE815D,86,113,135,6);
                Rect(light,87,113,5,36);
                Rect(light,214,113,5,36);
                if(city) for(int i=0;i<5;i++) Rect(shadow,100+i*24,63,18,31);
            }
            else
            {
                Rect(shadow,201,55,12,26);
                Shape(roof,75,94,108,59,235,59,277,94);
                Shape(wall,83,94,126,56,168,94);
                Shape(shadow,74,96,126,50,178,96,167,96,126,59,85,96);
                Rect(shadow,120,76,13,12);
            }
            Rect(shadow,157,116,24,33);
            Rect(0xAE613F,161,118,17,31);
            Rect(light,173,133,2,3);
            foreach (int x in new[]{105,128,190,237})
            {
                Rect(shadow,x,119,17,21);
                Rect(0xFEC17A,x+2,121,5,16);
                Rect(light,x+9,121,6,16);
            }
            Rect(0xEBD2AA,149,149,42,4);
            Rect(0xBB9272,145,153,50,4);
            if (city || desert)
            {
                Shape(shadow,288,154,298,42,302,43,296,155);
                for (int i=-1;i<=1;i+=2)
                {
                    Shape(shadow,300,44,300+14*i,29,300+35*i,28,300+46*i,39,300+24*i,36);
                    Shape(shadow,300,42,300+26*i,46,300+33*i,69,300+17*i,53);
                    Shape(shadow,300,46,300+5*i,25,300+19*i,14,300+12*i,30);
                }
            }
            Shape(shadow,0,134,45,143,70,138,97,156,149,160,88,185,0,185);
            Shape(shadow,360,136,316,154,285,144,260,156,211,160,269,185,360,185);
            g.Restore(state);
        }
    }
}
