using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using GTA;
using GTA.Native;
using GTA.UI;
using LumenSante.Apps;
using LumenSante.Persistence;
using LumenSante.Runtime;

namespace LumenSante.Interface
{
    internal static class AstraOsAppRegistry
    {
        internal const string Health = "LSHP";
        internal const string Radiography = "X-ray";
        internal const string Resonance = "MRI";

        internal static string ImagingApp(string app)
        {
            if(app==null || app==Radiography || app==Resonance) return app;
            throw new InvalidOperationException("Unknown workstation app.");
        }
    }

    internal sealed class AstraBoot
    {
        const int Duration=3000;
        readonly HashSet<string> ready=new HashSet<string>();
        string pending;
        int started;

        internal bool Begin(string station,int now)
        {
            pending=ready.Contains(station) ? null : station;
            started=now;
            return pending!=null;
        }

        internal void Cancel() => pending=null;

        internal int LitDots(int now)
        {
            if(pending==null) return 0;
            int elapsed=unchecked(now-started);
            if(elapsed<Duration) return 1+Math.Max(0,elapsed)*AstraArtwork.Dots/Duration;
            ready.Add(pending);
            pending=null;
            return 0;
        }
    }

    internal sealed class AstraOsRenderer
    {
        readonly string root;
        readonly HealthSettings settings;
        readonly LshpController actions;
        readonly Func<LshpShift> shift;
        readonly AstraArtwork art = new AstraArtwork();
        readonly Dictionary<(string,int,int),(CustomSprite Sprite,int Side)> icons =
            new Dictionary<(string,int,int),(CustomSprite,int)>();
        readonly AstraBoot boot=new AstraBoot();
        CustomSprite page, cursor, light, splash;
        string owner, error, exam, window;
        bool preferences, held;
        (string,string,string,string,bool,bool,int,CalloutFrequency,LshpShift) stamp;

        internal AstraOsRenderer(string root,HealthSettings settings,Func<LshpShift> shift,Action<StaffUniform> edit)
        {
            this.root=root;
            this.settings=settings;
            this.shift=shift;
            actions=new LshpController(settings,edit);
        }

        static void Sound(string effect)
        {
            try { Function.Call(Hash.PLAY_SOUND_FRONTEND,-1,effect,"HUD_FRONTEND_DEFAULT_SOUNDSET",true); }
            catch(Exception) { /* Audio is optional. Keep the workstation usable. */ }
        }

        internal void Open(string station,string app)
        {
            owner=settings.Owner;
            exam=AstraOsAppRegistry.ImagingApp(app);
            error=settings.Warning;
            held=true;
            if(boot.Begin(station,Game.GameTime)) Sound("SELECT");
        }

        internal void Close()
        {
            boot.Cancel();
            owner=exam=window=error=null;
            preferences=false;
            art.Controls.Clear();
            art.Glyphs.Clear();
            stamp=default;
            page=null;
        }

        internal DesktopAction Draw(string patient,bool scanning,int progress)
        {
            if(owner==null || owner!=settings.Owner) return DesktopAction.Exit;
            string cache=Path.Combine(root,"cache","astra-os");
            if(light==null)
            {
                using(var pixel=new Bitmap(8,8))
                {
                    using(var g=Graphics.FromImage(pixel)) g.Clear(Color.FromArgb(32,225,169));
                    light=new CustomSprite(HudTextureFiles.SaveGenerated(pixel,cache),SizeF.Empty,PointF.Empty,Color.White);
                }
            }
            float aspect=Function.Call<float>(Hash.GET_ASPECT_RATIO,false);
            if(!(aspect>0)) aspect=16f/9;
            float dy=Math.Min(.94f/AstraArtwork.Height,.96f*aspect/AstraArtwork.Width), dx=dy/aspect;
            float left=.5f-AstraArtwork.Width*dx/2, top=.5f-AstraArtwork.Height*dy/2;
            void DrawMonitor(CustomSprite sprite)
            {
                sprite.Position=new PointF(left*1280,top*720);
                sprite.Size=new SizeF(AstraArtwork.Width*dx*1280,AstraArtwork.Height*dy*720);
                sprite.Draw();
            }

            int dots=boot.LitDots(Game.GameTime);
            if(dots>0)
            {
                if(splash==null)
                {
                    using(var bitmap=art.BootScreen())
                        splash=new CustomSprite(HudTextureFiles.SaveGenerated(bitmap,cache),SizeF.Empty,PointF.Empty,Color.White);
                }
                DrawMonitor(splash);
                light.Size=new SizeF(AstraArtwork.DotSize*dx*1280,AstraArtwork.DotSize*dy*720);
                for(int i=0;i<dots;i++)
                {
                    int x=AstraArtwork.DotX+i*AstraArtwork.Pitch;
                    light.Position=new PointF((left+x*dx)*1280,(top+AstraArtwork.DotY*dy)*720);
                    light.Draw();
                }
                return DesktopAction.None;
            }

            if(cursor==null)
                cursor=new CustomSprite(HudTextureFiles.Prepare(Path.Combine(root,"assets","phone","cursor.png"),cache),
                    SizeF.Empty,PointF.Empty,Color.White);
            var current=shift();
            var key=(exam,window,patient,error,preferences,scanning,settings.PatientLimit,settings.Frequency,current);
            if(page==null || !key.Equals(stamp))
            {
                using(var bitmap=art.Render(exam,window,patient,error,scanning,new LshpView(settings,preferences,current)))
                    page=new CustomSprite(HudTextureFiles.SaveGenerated(bitmap,cache),SizeF.Empty,PointF.Empty,Color.White);
                stamp=key;
            }
            DrawMonitor(page);
            var screen=Screen.Resolution;
            foreach(var glyph in art.Glyphs)
            {
                int scale=Math.Max(1,(int)Math.Round(glyph.Size*dy*screen.Height/24));
                var id=(glyph.Name,scale,glyph.Tint);
                if(!icons.TryGetValue(id,out var icon))
                {
                    using(var pixels=AstraArtwork.Pixels(glyph.Name,scale,glyph.Tint))
                        icon=(new CustomSprite(HudTextureFiles.SaveGenerated(pixels,cache),
                            SizeF.Empty,PointF.Empty,Color.White),pixels.Width);
                    icons.Add(id,icon);
                }
                float x=(float)Math.Round((left+glyph.X*dx)*screen.Width)-icon.Side/2;
                float y=(float)Math.Round((top+glyph.Y*dy)*screen.Height)-icon.Side/2;
                icon.Sprite.Position=new PointF(x*1280/screen.Width,y*720/screen.Height);
                icon.Sprite.Size=new SizeF(icon.Side*1280f/screen.Width,icon.Side*720f/screen.Height);
                icon.Sprite.Draw();
            }
            void Bar(float x,float y,float w,float h)
            {
                if(w<=0) return;
                light.Position=new PointF((left+(x+AstraArtwork.AppX)*dx)*1280,(top+(y+AstraArtwork.AppY)*dy)*720);
                light.Size=new SizeF(w*dx*1280,h*dy*720);
                light.Draw();
            }

            // Live values use small primitives so no new texture is created per second or scan frame.
            if(window==AstraOsAppRegistry.Health && !preferences && current?.End is DateTime end)
            {
                var remaining=end-UniversityRuntime.Now();
                var time=(remaining<TimeSpan.Zero ? TimeSpan.Zero : remaining).ToString(@"hh\:mm\:ss");
                for(int i=0;i<time.Length;i++)
                {
                    int x=665+20*i;
                    if(time[i]==':') { Bar(x+6,235,4,4); Bar(x+6,245,4,4); continue; }
                    int mask=Segments[time[i]-'0'];
                    for(int j=0;j<7;j++)
                    {
                        if((mask&(1<<j))==0) continue;
                        if(j<3) Bar(x+2,229+j*11,11,3);
                        else Bar(x+(j%2==0 ? 12 : 0),231+(j>=5 ? 11 : 0),3,9);
                    }
                }
            }
            if(window!=null && window==exam && scanning) Bar(288,399,512*Math.Min(100,progress)/100f,16);

            float mx=Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL,0,(int)Control.CursorX);
            float my=Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL,0,(int)Control.CursorY);
            cursor.Position=new PointF(mx*1280,my*720);
            cursor.Size=new SizeF(22*dx*1280,32*dy*720);
            cursor.Draw();
            bool down=Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED,0,(int)Control.CursorAccept) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED,2,(int)Control.CursorAccept);
            bool click=down && !held;
            held=down;
            if(!click) return DesktopAction.None;
            foreach(var button in art.Controls)
                if(button.Area.Contains((mx-left)/dx,(my-top)/dy))
                {
                    Sound("NAV_UP_DOWN");
                    return Click(button.Action,scanning,patient!=null);
                }
            return DesktopAction.None;
        }

        // Horizontal segments top to bottom, then left/right for each half.
        static readonly int[] Segments={125,80,55,87,90,79,111,81,127,95};

        DesktopAction Click(string action,bool scanning,bool ready)
        {
            bool saved=true;
            switch(action)
            {
                case "exit": return DesktopAction.Disconnect;
                case "close":
                    if(window==exam && scanning) return DesktopAction.Exit;
                    if(window==AstraOsAppRegistry.Health) preferences=false;
                    window=null;
                    break;
                case AstraOsAppRegistry.Health: window=action; break;
                case "exam": window=exam; break;
                case "start": if(ready && !scanning) return DesktopAction.Start; break;
                case "shift": preferences=false; break;
                case "settings": preferences=true; break;
                case "less": saved=actions.AdjustLimit(-1); break;
                case "more": saved=actions.AdjustLimit(1); break;
                default:
                    var parts=action.Split('/');
                    if(parts[0]=="frequency") saved=actions.ChangeFrequency((CalloutFrequency)int.Parse(parts[1]));
                    if(parts[0]=="uniform")
                    {
                        if(ready) { error="Finish or cancel the referral before editing uniforms."; return DesktopAction.None; }
                        actions.EditUniform((StaffRole)int.Parse(parts[1]),parts[2]=="1");
                        return DesktopAction.Exit;
                    }
                    break;
            }
            error=saved ? settings.Warning : "Change rejected. Check active visits and file permissions.";
            return DesktopAction.None;
        }
    }
}
