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
        internal const string Clinic = "Clinic";
        internal const string Radiography = "X-ray";
        internal const string Resonance = "MRI";

        internal static string ImagingApp(string app)
        {
            if(app==null || app==Clinic || app==Radiography || app==Resonance) return app==Clinic ? null : app;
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
        readonly Func<ClinicView> clinicView;
        readonly Func<string,DesktopAction> clinicAction;
        readonly AstraArtwork art = new AstraArtwork();
        ClinicDesktop desktop;
        readonly ClinicPortrait portrait=new ClinicPortrait();
        readonly Dictionary<(string,int,int),(CustomSprite Sprite,int Side)> icons =
            new Dictionary<(string,int,int),(CustomSprite,int)>();
        readonly AstraBoot boot=new AstraBoot();
        CustomSprite page, cursor, light, splash;
        string owner, error, exam, window, behind, stationApp;
        bool preferences, notices, held;
        int noticeOffset;
        string movingApp;
        Point grab;
        (string,string,string,string,string,string,bool,bool,int,int,CalloutFrequency,LshpShift) stamp;

        internal AstraOsRenderer(string root,HealthSettings settings,Func<LshpShift> shift,Action<StaffUniform> edit,
            Func<ClinicView> clinicView,Func<string,DesktopAction> clinicAction)
        {
            this.root=root;
            this.settings=settings;
            this.shift=shift;
            this.clinicView=clinicView;
            this.clinicAction=clinicAction;
            actions=new LshpController(settings,edit);
        }

        static void Sound(string effect)
        {
            try { Function.Call(Hash.PLAY_SOUND_FRONTEND,-1,effect,"HUD_FRONTEND_DEFAULT_SOUNDSET",true); }
            catch(Exception) { /* Audio is optional. Keep the workstation usable. */ }
        }

        internal void Open(string station,string app)
        {
            if(owner!=null && owner!=settings.Owner) Close();
            if(stationApp!=app)
            {
                behind=null;
                preferences=notices=false;
                window=app==AstraOsAppRegistry.Clinic && desktop?.Stack.Count>0 ? AstraOsAppRegistry.Clinic : null;
            }
            owner=settings.Owner;
            stationApp=app;
            exam=AstraOsAppRegistry.ImagingApp(app);
            error=settings.Warning;
            held=true;
            if(boot.Begin(station,Game.GameTime)) Sound("SELECT");
        }

        internal void Close()
        {
            portrait.ReleasePhoto();
            desktop=null;
            art.ResetPositions();
            movingApp=null;
            boot.Cancel();
            owner=exam=window=behind=error=stationApp=null;
            preferences=notices=false;
            noticeOffset=0;
            art.Controls.Clear();
            art.Glyphs.Clear();
            stamp=default;
            page=null;
        }

        internal void Suspend()
        {
            movingApp=null;
            desktop?.CancelDrag();
            portrait.ReleasePhoto();
            if(desktop!=null) desktop.HasPhoto=false;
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
            var clinic=(window==AstraOsAppRegistry.Clinic || behind==AstraOsAppRegistry.Clinic) && desktop!=null ?
                clinicView?.Invoke() : null;
            ClinicPanel photoPanel=null;
            if(clinic!=null)
            {
                desktop.Sync(clinic);
                photoPanel=desktop.Stack.Find(p=>p.Kind==ClinicWindow.Chart && p.VisitId==clinic.ActiveId);
                portrait.Update(photoPanel==null ? 0 : clinic.PatientHandle);
                desktop.HasPhoto=portrait.Ready;
            }
            string clinicKey=clinic==null ? null : desktop.Revision+"|"+portrait.Ready+"|"+clinic.Stamp;
            if(notices) clinicKey+="history/"+noticeOffset+"/"+settings.Notices.Length+"/"+
                (settings.Notices.Length==0 ? "" : settings.Notices[0].VisitId);
            clinicKey+="|behind="+behind;
            var key=(exam,stationApp,window,patient,error,clinicKey,preferences,scanning,
                settings.PatientLimit,settings.ClinicQueueSize,settings.Frequency,current);
            if(page==null || !key.Equals(stamp))
            {
                using(var bitmap=art.Render(exam,stationApp,window,patient,error,scanning,
                    new LshpView(settings,preferences,current,noticeOffset,notices),clinic,desktop,behind))
                    page=new CustomSprite(HudTextureFiles.SaveGenerated(bitmap,cache),SizeF.Empty,PointF.Empty,Color.White);
                stamp=key;
            }
            if(photoPanel!=null) portrait.DrawPhoto(photoPanel.Bounds,left,top,dx,dy);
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
            var shell=window==null ? Rectangle.Empty : art.AppBounds(window,behind!=null);
            int offsetX=shell.X-AstraArtwork.AppX-180,offsetY=shell.Y-AstraArtwork.AppY-82;
            void Bar(float x,float y,float w,float h)
            {
                if(w<=0) return;
                x+=offsetX;
                y+=offsetY;
                light.Position=new PointF((left+(x+AstraArtwork.AppX)*dx)*1280,(top+(y+AstraArtwork.AppY)*dy)*720);
                light.Size=new SizeF(w*dx*1280,h*dy*720);
                light.Draw();
            }

            // Live values use small primitives so no new texture is created per second or scan frame.
            if(window==AstraOsAppRegistry.Health && !preferences && !notices && current?.End is DateTime end)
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
            offsetX=offsetY=0;

            float mx=Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL,0,(int)Control.CursorX);
            float my=Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL,0,(int)Control.CursorY);
            bool down=Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED,0,(int)Control.CursorAccept) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED,2,(int)Control.CursorAccept);
            bool click=down && !held;
            held=down;
            var mouse=new Point((int)((mx-left)/dx),(int)((my-top)/dy));
            var panel=clinic==null ? null : desktop.At(mouse);
            bool overFront=window==AstraOsAppRegistry.Clinic ? panel!=null :
                window!=null && shell.Contains(mouse);
            if(click && !overFront && behind!=null && (behind==AstraOsAppRegistry.Clinic ? panel!=null :
                art.AppBounds(behind,true).Contains(mouse)) && desktop?.Dragging!=true)
            {
                (window,behind)=(behind,window);
                click=window!=AstraOsAppRegistry.Clinic;
                if(click) shell=art.AppBounds(window,true);
                panel=null;
                // The old foreground controls are still cached until the next draw.
                if(click && (mouse.Y>=shell.Top+43 || mouse.X>=shell.Right-52)) click=false;
            }
            if(window!=AstraOsAppRegistry.Clinic) panel=null;
            if(click && window!=null && window!=AstraOsAppRegistry.Clinic && shell.Contains(mouse) &&
                mouse.Y<shell.Top+43 && mouse.X<shell.Right-52)
            {
                movingApp=window;
                grab=new Point(mouse.X-shell.X,mouse.Y-shell.Y);
            }
            bool dragging=movingApp!=null || clinic!=null && desktop.Dragging;
            if(dragging)
            {
                Rectangle r;
                if(movingApp!=null)
                {
                    r=ClinicDesktop.MoveWithinMonitor(shell,mouse,grab);
                    if(!down)
                    {
                        art.MoveApp(movingApp,r.Location);
                        movingApp=null;
                        page=null;
                    }
                }
                else
                {
                    desktop.Drag(mouse,down);
                    r=desktop.DragOutline;
                }
                int x=r.X-AstraArtwork.AppX,y=r.Y-AstraArtwork.AppY;
                Bar(x,y,r.Width,3);
                Bar(x,y+r.Height-3,r.Width,3);
                Bar(x,y,3,r.Height);
                Bar(x+r.Width-3,y,3,r.Height);
            }
            else if(panel!=null && panel==desktop.Front)
            {
                var hit=art.ClinicHit(panel,mouse);
                if(hit.Action!=null)
                    Bar(hit.Area.X-AstraArtwork.AppX,hit.Area.Bottom-3-AstraArtwork.AppY,hit.Area.Width,3);
            }
            cursor.Position=new PointF(mx*1280,my*720);
            cursor.Size=new SizeF(22*dx*1280,32*dy*720);
            cursor.Draw();
            if(dragging) return DesktopAction.None;
            if(panel!=null && clinic!=null)
            {
                bool Scroll(int control) => Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED,0,control) ||
                    Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED,2,control);
                if(!down && Scroll(241)) desktop.Scroll(panel.Kind,-1,clinic);
                if(!down && Scroll(242)) desktop.Scroll(panel.Kind,1,clinic);
                if(!click) return DesktopAction.None;
                var hit=art.ClinicHit(panel,mouse);
                var command=desktop.Press(panel,mouse,hit.Action,clinic);
                if(hit.Action!=null) Sound("NAV_UP_DOWN");
                return command==null ? DesktopAction.None : Click(command,scanning,patient!=null);
            }
            if(!click) return DesktopAction.None;
            for(int i=art.Controls.Count-1;i>=0;i--)
            {
                var button=art.Controls[i];
                if(overFront && (button.Action=="exam" || button.Action==AstraOsAppRegistry.Health ||
                    button.Action==AstraOsAppRegistry.Clinic)) continue;
                if(button.Area.Contains((mx-left)/dx,(my-top)/dy))
                {
                    Sound("NAV_UP_DOWN");
                    return Click(button.Action,scanning,patient!=null);
                }
            }
            return DesktopAction.None;
        }

        // Horizontal segments top to bottom, then left/right for each half.
        static readonly int[] Segments={125,80,55,87,90,79,111,81,127,95};

        DesktopAction Click(string action,bool scanning,bool ready)
        {
            void Focus(string app)
            {
                if(window==app) return;
                behind=window;
                window=app;
            }
            bool saved=true;
            switch(action)
            {
                case "exit": return DesktopAction.Disconnect;
                case "close":
                    if(window==exam && scanning) return DesktopAction.Exit;
                    if(window==AstraOsAppRegistry.Health) preferences=notices=false;
                    window=behind;
                    behind=null;
                    break;
                case AstraOsAppRegistry.Health: Focus(action); break;
                case AstraOsAppRegistry.Clinic:
                    Focus(action);
                    if(desktop==null)
                    {
                        desktop=new ClinicDesktop();
                    }
                    desktop.EnsureQueue();
                    break;
                case "exam": Focus(exam); break;
                case "start": if(ready && !scanning) return DesktopAction.Start; break;
                case "shift": preferences=notices=false; break;
                case "settings": preferences=true; notices=false; break;
                case "notifications": notices=true; preferences=false; noticeOffset=0; break;
                case "older": noticeOffset=Math.Min(Math.Max(0,settings.Notices.Length-LshpView.VisibleNotices),
                    noticeOffset+LshpView.VisibleNotices); break;
                case "newer": noticeOffset=Math.Max(0,noticeOffset-LshpView.VisibleNotices); break;
                case "less": saved=actions.AdjustLimit(-1); break;
                case "more": saved=actions.AdjustLimit(1); break;
                case "queue-less": saved=actions.AdjustClinicQueue(-1); break;
                case "queue-more": saved=actions.AdjustClinicQueue(1); break;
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
            if(action.StartsWith("clinic/",StringComparison.Ordinal))
                return clinicAction?.Invoke(action) ?? DesktopAction.None;
            error=saved ? settings.Warning : "Change rejected. Check file permissions.";
            return DesktopAction.None;
        }
    }
}
