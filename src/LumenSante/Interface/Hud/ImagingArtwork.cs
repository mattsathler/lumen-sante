using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace LumenSante.Interface
{
    internal enum ImagingMode { Mri, Xray }

    internal static class ImagingArtwork
    {
        internal const int Width=512, Height=480;
        internal static readonly RectangleF Button=new RectangleF(28,358,456,54);

        internal static Bitmap Render(ImagingMode mode,bool scanning)
        {
            bool xray=mode==ImagingMode.Xray;
            var image=new Bitmap(1024,1024,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(image))
            using(var center=new StringFormat { Alignment=StringAlignment.Center, LineAlignment=StringAlignment.Center })
            {
                g.ScaleTransform(1024f/Width,1024f/Height);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                Color Ink(int value) => Color.FromArgb(255,Color.FromArgb(value));
                const int white=0xf1f6fc, mint=0x59e7d4, muted=0x99abc0;
                void Box(float x,float y,float w,float h,float r,int fill,int edge)
                {
                    using(var path=PhoneFrameArtwork.Rounded(new RectangleF(x,y,w,h),r))
                    using(var b=new SolidBrush(Ink(fill)))
                    using(var p=new Pen(Ink(edge)))
                    { g.FillPath(b,path); g.DrawPath(p,path); }
                }
                void Label(string text,float x,float y,float size,int color,bool bold=false,bool centered=false)
                {
                    using(var font=new Font("Segoe UI",size,bold ? FontStyle.Bold : FontStyle.Regular,GraphicsUnit.Pixel))
                    using(var brush=new SolidBrush(Ink(color)))
                    {
                        center.Alignment=centered ? StringAlignment.Center : StringAlignment.Near;
                        g.DrawString(text,font,brush,x,y,center);
                    }
                }
                void Dot(float x,float y,int r,int color)
                {
                    using(var brush=new SolidBrush(Ink(color))) g.FillEllipse(brush,x-r,y-r,2*r,2*r);
                }
                Box(1,1,510,478,17,0x0b1723,0x20505a);
                Box(2,2,508,69,16,0x091321,0x091321);
                using(var b=new SolidBrush(Ink(0x091321))) g.FillRectangle(b,2,43,508,29);
                using(var p=new Pen(Ink(0x173444))) g.DrawLine(p,2,72,510,72);
                Box(28,19,34,34,8,0x103031,0x156455);
                using(var b=new SolidBrush(Ink(mint)))
                { g.FillRectangle(b,38,34,14,4); g.FillRectangle(b,43,29,4,14); }
                Label("ECLIPSE HOSPITAL",73,36,16,white,true);
                Box(294,23,190,26,13,0x0e2931,0x1c5156);
                Label("DIAGNÓSTICO POR IMAGEM",389,36,11,0x89dfd4,true,true);

                if(!scanning)
                {
                    Label(xray ? "Raio X" : "Ressonância Magnética",25,115,27,white,true);
                    Label(xray ? "Radiografia digital   ·   Protocolo padrão" : "MRI   ·   Protocolo padrão",26,151,14,muted);
                    Box(431,99,53,53,12,0x192534,0x283749);
                    using(var pen=new Pen(Ink(mint),2) { StartCap=LineCap.Round, EndCap=LineCap.Round })
                    {
                        if(xray)
                        {
                            g.DrawRectangle(pen,446,113,22,24);
                            g.DrawLine(pen,457,117,457,133);
                            for(int y=119;y<=129;y+=5)
                                g.DrawBezier(pen,450,y+2,454,y-1,460,y-1,464,y+2);
                        }
                        else
                        {
                            g.DrawArc(pen,446,114,22,22,0,270);
                            g.DrawArc(pen,450,118,14,14,0,270);
                            g.DrawLines(pen,new[]{new Point(464,115),new Point(464,119),new Point(468,119)});
                            Dot(457,125,3,mint);
                        }
                    }
                    Box(28,186,456,147,13,0x0e1929,0x233447);
                    using(var p=new Pen(Ink(0x203044)))
                    { g.DrawLine(p,29,240,483,240); g.DrawLine(p,29,286,483,286); }
                    Dot(52,213,10,0x112a31); Dot(52,213,6,0x36d59e);
                    Label("Paciente posicionado",69,213,16,white,true);
                    Dot(455,213,11,0x13393b);
                    using(var pen=new Pen(Ink(mint),2))
                        g.DrawLines(pen,new[]{new Point(450,213),new Point(454,217),new Point(460,209)});
                    Dot(52,263,4,0x208c88); Dot(52,309,4,0x208c88);
                    Label("Operador no console",69,263,14,0xc8d3e1);
                    Label("Confirmado",424,263,13,mint,false,true);
                    Label(xray ? "Sala de radiografia" : "Sala de ressonância",69,309,14,0xc8d3e1);
                    Label("Reservada",424,309,13,mint,false,true);
                }
                else
                {
                    Label(xray ? "Radiografia em curso" : "Escaneamento em curso",25,115,25,white,true);
                    Label(xray ? "Capturando imagem…" : "Adquirindo imagens…",26,151,14,mint);
                    Box(28,186,456,147,13,0x060e1d,0x15404c);
                    using(var grid=new Pen(Ink(0x0e1c2c),.65f))
                    {
                        for(int i=1;i<12;i++) g.DrawLine(grid,28+i*38,187,28+i*38,332);
                        for(int i=1;i<6;i++) g.DrawLine(grid,29,186+i*24,483,186+i*24);
                    }
                    Dot(46,205,3,0x2dbdae);
                    Label(xray ? "RX  ·  Digital" : "MRI  ·  T1/T2",55,205,12,mint,true);
                    if(xray) DrawRadiograph(g);
                    else
                    {
                        var signal=new PointF[429];
                        for(int i=0;i<signal.Length;i++)
                        {
                            double t=(i-214)/34.0;
                            signal[i]=new PointF(42+i,263-(float)(39*Math.Exp(-t*t/3)*Math.Sin(t*13)));
                        }
                        foreach(int w in new[]{12,6,2})
                        using(var pen=new Pen(Color.FromArgb(w==2 ? 255 : 18,Ink(mint)),w) { LineJoin=LineJoin.Round })
                            g.DrawLines(pen,signal);
                    }
                    Label("Aguarde o término do exame",256,314,12,muted,false,true);
                }
                using(var path=PhoneFrameArtwork.Rounded(Button,13))
                using(var brush=new LinearGradientBrush(Button,Ink(scanning ? 0x1a2738 : 0x35d49e),
                    Ink(scanning ? 0x1a2738 : 0x2ed1c1),0f))
                using(var pen=new Pen(Ink(scanning ? 0x354459 : 0x38d4b5)))
                { g.FillPath(brush,path); g.DrawPath(pen,path); }
                if(!scanning)
                {
                    using(var p=new Pen(Ink(0x05152a),1.8f)) g.DrawEllipse(p,185,378,14,14);
                    using(var b=new SolidBrush(Ink(0x05152a)))
                        g.FillPolygon(b,new[]{new Point(191,382),new Point(191,388),new Point(195,385)});
                }
                Label(scanning ? "Cancelar exame" : "Iniciar exame",scanning ? 256 : 268,385,17,
                    scanning ? white : 0x05152a,true,true);
                Box(164,429,82,23,6,0x1b2839,0x3b495e);
                Label("Backspace",205,440,12,white,true,true);
                Label(scanning ? "para interromper" : "para cancelar",252,440,13,muted);
            }
            return image;
        }

        static void DrawRadiograph(Graphics g)
        {
            var state=g.Save();
            g.TranslateTransform(256,199);
            using(var spine=new SolidBrush(Color.FromArgb(135,148,228,244)))
                for(int i=0;i<16;i++) g.FillRectangle(spine,-4,i*6,8,5);
            foreach(int side in new[]{-1,1})
            {
                var half=g.Save();
                g.ScaleTransform(side,1);
                using(var guide=new Pen(Color.FromArgb(130,89,231,212),1.2f))
                {
                    g.DrawLines(guide,new[]{new Point(69,3),new Point(81,3),new Point(81,15)});
                    g.DrawLines(guide,new[]{new Point(69,94),new Point(81,94),new Point(81,82)});
                }
                foreach(int width in new[]{8,4,2})
                using(var bone=new Pen(Color.FromArgb(width==2 ? 195 : 32,161,239,255),width)
                    { StartCap=LineCap.Round, EndCap=LineCap.Round })
                {
                    g.DrawBezier(bone,6,22,23,20,35,6,56,15);
                    for(int i=0;i<9;i++)
                    {
                        float y=9+i*7.6f, span=58-(i-5)*(i-5)*.94f;
                        g.DrawBezier(bone,5,y,span*.66f,y-8,span,y+6,span,y+16);
                        g.DrawBezier(bone,span,y+16,span,y+26,32,y+31,11+i*2,y+19);
                    }
                }
                g.Restore(half);
            }
            g.Restore(state);
        }
    }
}
