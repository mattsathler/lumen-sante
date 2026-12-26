using GTA;
using GTA.Native;
using GTA.UI;
using System;
using System.Drawing;
using System.IO;

namespace LumenSante.Interface
{
    internal sealed class ImagingPanel
    {
        readonly string root;
        readonly Action<string> log;
        readonly CustomSprite[,] pages=new CustomSprite[2,2];
        CustomSprite highlight,beam,pointer;
        bool unavailable;

        internal ImagingPanel(string root,Action<string> log)
        {
            this.root=root;
            this.log=log;
        }

        void Load()
        {
            string cache=Path.Combine(root,"cache","imaging");
            CustomSprite Sprite(string path) => new CustomSprite(path,SizeF.Empty,PointF.Empty,Color.White);
            using(var image=new Bitmap(512,64))
            using(var g=Graphics.FromImage(image))
            using(var path=PhoneFrameArtwork.Rounded(new RectangleF(1,1,510,62),15))
            {
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using(var b=new SolidBrush(Color.FromArgb(36,Color.White))) g.FillPath(b,path);
                g.DrawPath(Pens.White,path);
                highlight=Sprite(HudTextureFiles.SaveGenerated(image,cache));
            }
            using(var image=new Bitmap(64,128))
            {
                for(int y=0;y<128;y++)
                for(int x=0;x<64;x++)
                {
                    double intensity=Math.Exp((x-63)/12.0)*Math.Sin(y*Math.PI/127);
                    image.SetPixel(x,y,Color.FromArgb((int)((x>=62 ? 240 : 90)*intensity),92,251,226));
                }
                beam=Sprite(HudTextureFiles.SaveGenerated(image,cache));
            }
            pointer=Sprite(HudTextureFiles.Prepare(Path.Combine(root,"assets","phone","cursor.png"),cache));
        }

        internal bool Draw(ImagingMode mode,bool scanning,int elapsed,ref bool armed)
        {
            int index=(int)mode;
            if(!unavailable && pages[index,0]==null)
            {
                try
                {
                    if(pointer==null) Load();
                    for(int i=0;i<2;i++)
                    using(var image=ImagingArtwork.Render(mode,i==1))
                    {
                        var path=HudTextureFiles.SaveGenerated(image,Path.Combine(root,"cache","imaging"));
                        pages[index,i]=new CustomSprite(path,SizeF.Empty,PointF.Empty,Color.White);
                    }
                }
                catch(Exception error) { unavailable=true; log(mode+" artwork unavailable: "+error); }
            }
            if(unavailable) return DrawFallback(mode==ImagingMode.Xray ? "Raio X" : "MRI",scanning,ref armed);
            var resolution=Screen.Resolution;
            float dx=resolution.Height/(720f*resolution.Width);
            float left=.5f-ImagingArtwork.Width*dx/2, top=(720-ImagingArtwork.Height)/2f;
            float mx=Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL,0,(int)Control.CursorX);
            float my=Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL,0,(int)Control.CursorY);
            var button=ImagingArtwork.Button;
            bool hover=button.Contains((mx-left)/dx,my*720-top);
            void Show(CustomSprite sprite,float x,float y,float w,float h)
            {
                sprite.Position=new PointF((left+x*dx)*1280,top+y);
                sprite.Size=new SizeF(w*dx*1280,h);
                sprite.Draw();
            }
            Function.Call(Hash.DRAW_RECT,.5f,.5f,1f,1f,4,16,25,175,false);
            Show(pages[index,scanning ? 1 : 0],0,0,ImagingArtwork.Width,ImagingArtwork.Height);
            if(scanning)
            {
                float phase=(elapsed%1800)/1800f;
                if(mode==ImagingMode.Xray) Show(beam,135+202*phase,196,36,102);
                else Show(beam,38+386*phase,211,48,104);
            }
            if(hover) Show(highlight,button.X,button.Y,button.Width,button.Height);
            Show(pointer,(mx-left)/dx,my*720-top,17,25);
            return Click(hover,ref armed);
        }

        static bool Click(bool hover,ref bool armed)
        {
            bool down=Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED,0,(int)Control.CursorAccept) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED,0,(int)Control.Attack);
            return AcceptClick(hover,down,ref armed);
        }

        internal static bool AcceptClick(bool hover,bool down,ref bool armed)
        {
            bool clicked=armed && down && hover;
            armed=!down;
            return clicked;
        }
        const int ButtonLeft=30, ButtonTop=166, ButtonWidth=360, ButtonHeight=44;
        const uint White=0xfff4f8ff, Mint=0xff57e2c4, Muted=0xffb4c7d9, Navy=0xff102235;

        static bool OverStart(float x,float y) =>
            x>=ButtonLeft && x<ButtonLeft+ButtonWidth && y>=ButtonTop && y<ButtonTop+ButtonHeight;

        static bool DrawFallback(string title,bool scanning,ref bool armed)
        {
            var resolution=Screen.Resolution;
            float dx=resolution.Height/(720f*resolution.Width), dy=1f/720f;
            float left=.5f-210*dx, top=.5f-124*dy;
            void Rect(float x,float y,float w,float h,uint color)
            {
                Function.Call(Hash.DRAW_RECT,left+(x+w*.5f)*dx,top+(y+h*.5f)*dy,w*dx,h*dy,
                    (color>>16)&255,(color>>8)&255,color&255,color>>24,false);
            }
            void Text(string value,float x,float y,float scale,uint color,bool centered=false)
            {
                Function.Call(Hash.SET_TEXT_FONT,4);
                Function.Call(Hash.SET_TEXT_SCALE,0f,scale);
                Function.Call(Hash.SET_TEXT_CENTRE,centered);
                Function.Call(Hash.SET_TEXT_COLOUR,(color>>16)&255,(color>>8)&255,color&255,color>>24);
                Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT,"STRING");
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,value);
                Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT,left+x*dx,top+y*dy,0);
            }

            Function.Call(Hash.SET_MOUSE_CURSOR_THIS_FRAME);
            float mx=Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL,0,(int)Control.CursorX);
            float my=Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL,0,(int)Control.CursorY);
            bool hover=OverStart((mx-left)/dx,(my-top)/dy);
            bool start=Click(hover,ref armed);

            Function.Call(Hash.DRAW_RECT,.5f,.5f,1f,1f,4,12,22,135,false);
            Rect(0,0,420,248,Navy);
            Rect(0,0,420,48,0xff1b344b);
            Rect(30,21,16,6,Mint);
            Rect(35,16,6,16,Mint);
            Text("ECLIPSE HOSPITAL",56,12,.36f,White);
            Text("DIAGNÓSTICO POR IMAGEM",252,14,.29f,Muted);
            Text(title,30,60,.82f,White);
            Rect(30,126,7,7,Mint);
            Text(scanning ? "Exame em curso" : "Paciente posicionado",46,116,.38f,Muted);
            Rect(ButtonLeft,ButtonTop,ButtonWidth,ButtonHeight,hover ? 0xff93f6de : Mint);
            Text(scanning ? "Cancelar exame" : "Iniciar exame",210,171,.51f,Navy,true);
            Text("Backspace para cancelar",210,217,.30f,Muted,true);
            Function.Call(Hash.SET_TEXT_CENTRE,false);
            return start;
        }
    }
}
