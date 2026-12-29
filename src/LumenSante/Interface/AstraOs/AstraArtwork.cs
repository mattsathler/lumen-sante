using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using LumenSante.Apps;
using LumenSante.Persistence;
using LumenSante.Runtime;

namespace LumenSante.Interface
{
    internal sealed partial class AstraArtwork
    {
        internal readonly List<(RectangleF Area,string Action)> Controls = new List<(RectangleF,string)>();
        const int Ink=0x152d2b, Teal=0x006458, Face=0xc8ccc5, White=0xf7f9ed, Dark=0x565e59;
        internal const int Width=1344, Height=820;
        // Both the live overlays and input use this same translation into the 1280 x 720 glass.
        internal const int AppX=Width/2-527, AppY=32+720/2-336;
        internal readonly List<(string Name,int X,int Y,int Size,int Tint)> Glyphs =
            new List<(string,int,int,int,int)>();
        Graphics g;

        void Fill(int color,int x,int y,int w,int h)
        {
            using(var brush=new SolidBrush(Color.FromArgb(color | unchecked((int)0xff000000))))
                g.FillRectangle(brush,x,y,w,h);
        }

        void Box(int x,int y,int w,int h,int color=Face,bool inset=false)
        {
            Fill(inset ? White : Dark,x,y,w,h);
            Fill(inset ? Dark : White,x,y,w-2,h-2);
            Fill(color,x+2,y+2,w-4,h-4);
        }

        void Text(string text,int x,int y,int w,int size=17,int color=Ink,bool center=false)
        {
            using(var font=new Font("Consolas",size,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(Color.FromArgb(color | unchecked((int)0xff000000))))
            using(var fmt=new StringFormat(StringFormatFlags.NoWrap) {
                Alignment=center ? StringAlignment.Center : StringAlignment.Near,
                LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter })
                g.DrawString(text,font,brush,new RectangleF(x,y-16,w,32),fmt);
        }

        void Button(string id,string title,int x,int y,int w,int h,bool selected=false,int color=Face)
        {
            Box(x,y,w,h,selected ? Teal : color,selected);
            if(id=="close") Glyph("times",AppX+x+4,AppY+y+2,24,Ink);
            else Text(title,x,y+h/2,w,17,selected ? White : id==null ? Dark : Ink,true);
            if(id!=null) Controls.Add((new RectangleF(x,y,w,h),id));
        }

        void Glyph(string name,int x,int y,int size,int tint)
        {
            Glyphs.Add((name,x+size/2,y+size/2,size,tint));
        }

        // The library PNGs encode a 24x24 grid at 2x. Pad to a supported HUD texture
        // size and draw one texel per screen pixel, including transparent margins.
        internal static Bitmap Pixels(string name,int scale,int tint)
        {
            using(var stream=typeof(AstraArtwork).Assembly.GetManifestResourceStream("AstraOS."+name+".png"))
            using(var mask=new Bitmap(stream))
            {
                int side=32;
                while(side<24*scale) side*=2;
                var pixels=new Bitmap(side,side);
                int pad=(side-24*scale)/2;
                var color=Color.FromArgb(tint | unchecked((int)0xff000000));
                for(int row=0;row<24*scale;row++)
                    for(int col=0;col<24*scale;col++)
                        if(mask.GetPixel(col/scale*2,row/scale*2).A>=128)
                            pixels.SetPixel(pad+col,pad+row,color);
                return pixels;
            }
        }

        void Icon(string id,string label,int y,string name)
        {
            Glyph(name,78,y,48,Teal);
            Text(label,40,y+62,124,16,Ink,true);
            Controls.Add((new RectangleF(44,y-8,116,88),id));
        }

        internal const int Dots=20, Pitch=18, DotSize=12, DotY=454;
        internal const int DotX=(Width-(Dots-1)*Pitch-DotSize)/2;

        void Frame()
        {
            g.ScaleTransform(2048f/Width,1024f/Height);
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            Fill(0x050506,0,0,Width,Height);
            Fill(0x343638,2,2,Width-5,Height-5);
            Fill(0x141517,5,5,Width-11,Height-11);
            Fill(0x292b2d,22,22,1300,740);
            Fill(0x050506,24,24,1296,736);
            Text("A S T R A   /   98",40,785,240,18,0x929698);
            for(int i=0;i<19;i++) Fill(0x060708,1034+8*i,779,4,13);
            Fill(0x39cd90,1221,782,16,6);
            Fill(0x050506,1258,771,44,29);
            Fill(0x282a2c,1260,773,40,25);
            Text("I",1258,785,44,17,0xb0b4b6,true);
        }

        internal Bitmap BootScreen()
        {
            Controls.Clear();
            Glyphs.Clear();
            var result=new Bitmap(2048,1024);
            using(g=Graphics.FromImage(result))
            {
                Frame();
                Fill(0x071514,32,32,1280,720);
                for(int y=32;y<752;y+=4) Fill(0x0a1b19,32,y,1280,1);
                using(var font=new Font("Consolas",90,FontStyle.Bold,GraphicsUnit.Pixel))
                using(var brush=new SolidBrush(Color.FromArgb(218,252,225)))
                using(var format=new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center })
                    g.DrawString("AstraOS",font,brush,new RectangleF(32,294,1280,120),format);
                for(int i=0;i<Dots;i++) Fill(0x21483e,DotX+i*Pitch,DotY,DotSize,DotSize);
            }
            return result;
        }

        internal static int ShellOffset(string app,bool paired) => !paired ? 0 :
            app==AstraOsAppRegistry.Health ? 78 : -65;
        internal static Rectangle ShellBounds(string app,bool paired) =>
            new Rectangle(AppX+180,AppY+82+ShellOffset(app,paired),698,512);

        readonly Dictionary<string,Point> positions=new Dictionary<string,Point>();
        internal Rectangle AppBounds(string app,bool paired)
        {
            var bounds=ShellBounds(app,paired);
            if(positions.TryGetValue(app,out var location)) bounds.Location=location;
            return bounds;
        }
        internal void MoveApp(string app,Point location)=>positions[app]=location;
        internal void ResetPositions()=>positions.Clear();

        internal Bitmap Render(string exam,string stationApp,string window,string patient,string error,bool scanning,
            LshpView view,ClinicView clinicView,ClinicDesktop desktop=null,string behind=null)
        {
            Controls.Clear();
            Glyphs.Clear();
            var result=new Bitmap(2048,1024);
            using(g=Graphics.FromImage(result))
            {
                Frame();
                Fill(0xd4dcc5,32,32,1280,720);
                for(int i=0;i<720;i+=4)
                {
                    Fill(0xcbd4bf,32,32+i,1280,1);
                    int x=1250-i;
                    Fill(0xb7cebc,x,32+i,1312-x,4);
                    Fill(0xb1c9b7,x,32+i,1312-x,1);
                }
                Text("AstraOS",1070,657,214,31,Teal);
                Text("ECLIPSE HOSPITAL",1070,699,214,18,Teal);
                Fill(Teal,1070,678,197,2);
                string scanner=exam=="MRI" ? "disc" : "camera";
                Icon("LSHP","LSHP",67,"heart");
                if(stationApp==AstraOsAppRegistry.Clinic) Icon(AstraOsAppRegistry.Clinic,"Clinic",185,"clipboard");
                else if(exam!=null) Icon("exam",exam.ToUpperInvariant(),185,scanner);
                Controls.Add((new RectangleF(1258,771,44,29),"exit"));
                void DrawApp(string app,bool front)
                {
                    if(app==null) return;
                    if(app==AstraOsAppRegistry.Clinic)
                    {
                        if(desktop!=null) DrawClinic(desktop,clinicView);
                        return;
                    }
                    var bounds=AppBounds(app,behind!=null);
                    Glyphs.RemoveAll(icon=>bounds.Contains(icon.X,icon.Y));
                    int firstControl=Controls.Count;
                    int firstGlyph=Glyphs.Count;
                    int offsetX=bounds.X-AppX-180,offsetY=bounds.Y-AppY-82;
                    var state=g.Save();
                    g.TranslateTransform(AppX+offsetX,AppY+offsetY);
                    Fill(Ink,184,86,694,508);
                    Box(180,82,694,508);
                    Fill(front ? Teal : 0x546a66,185,87,684,38);
                    Glyph(app=="LSHP" ? "heart" : scanner,AppX+198,AppY+94,24,White);
                    Text(app=="LSHP" ? "LSHP  /  LOS SANTOS HEALTH PROGRAM" :
                        app.ToUpperInvariant()+"  /  IMAGING CONSOLE",232,106,560,18,White);
                    Button("close","X",830,92,32,28);
                    if(app=="LSHP") Health(view);
                    else Imaging(exam,patient,scanning);
                    Box(192,542,670,36,Face,true);
                    Text(error ?? (scanning ? "Scanner active" : "Eclipse Hospital  /  Connected"),202,560,650,16,error==null ? Ink : 0x92241c);
                    g.Restore(state);
                    for(int i=firstGlyph;i<Glyphs.Count;i++)
                    {
                        var glyph=Glyphs[i];
                        glyph.X+=offsetX;
                        glyph.Y+=offsetY;
                        Glyphs[i]=glyph;
                    }
                    if(!front) Controls.RemoveRange(firstControl,Controls.Count-firstControl);
                    for(int i=firstControl;i<Controls.Count;i++)
                    {
                        var control=Controls[i];
                        control.Area.Offset(AppX+offsetX,AppY+offsetY);
                        Controls[i]=control;
                    }
                }
                DrawApp(behind,false);
                DrawApp(window,true);
            }
            return result;
        }



        void Health(LshpView view)
        {
            Button("shift","Current shift",201,144,178,40,!view.Settings && !view.Notifications);
            Button("notifications","Notifications",381,144,190,40,view.Notifications);
            Button("settings","Settings",573,144,144,40,view.Settings);
            Box(201,185,651,343,0xe4e7dd,true);
            if(view.Notifications)
            {
                if(view.Notices.Length==0) Text("No patient notifications yet.",213,343,624,18,Dark,true);
                int row=0;
                foreach(var notice in view.Notices.Skip(view.Scroll).Take(LshpView.VisibleNotices))
                {
                    int y=200+row++*54;
                    Box(216,y,621,50,White,true);
                    Text(notice.Patient,230,y+25,195,16);
                    Text(notice.Result,430,y+25,215,16,notice.Success ? Teal : 0x92241c);
                    Text(notice.Time,645,y+25,181,14,Dark);
                }
                if(view.Notices.Length>LshpView.VisibleNotices)
                {
                    Button(view.Scroll>0 ? "newer" : null,"Newer",557,479,136,34);
                    Button(view.Scroll+LshpView.VisibleNotices<view.Notices.Length ? "older" : null,"Older",701,479,136,34);
                }
                return;
            }
            if(view.Settings)
            {
                Text("Patient limit",222,220,146,17);
                Button(view.Limit>0 ? "less" : null,"-",370,201,40,38);
                Text(view.Limit.ToString(),410,220,54,21,Teal,true);
                Button(view.Limit<40 ? "more" : null,"+",464,201,40,38);
                Text("Clinic queue",534,220,146,17);
                Button(view.ClinicQueueSize>0 ? "queue-less" : null,"-",689,201,40,38);
                Text(view.ClinicQueueSize.ToString(),729,220,54,21,Teal,true);
                Button(view.ClinicQueueSize<HealthSettings.ClinicQueueMaximum ? "queue-more" : null,"+",783,201,40,38);
                Text("Callout frequency",222,270,190);
                Text(view.Interval.HasValue ? view.Interval+" min" : "Off",222,292,160,14,Teal);
                string[] values={"None","Low","Medium","High"};
                for(int i=0;i<4;i++) Button("frequency/"+i,values[i],423+i*101,254,97,39,i==(int)view.Frequency);
                Fill(0x9ca59b,220,309,606,2);
                Text("STAFF UNIFORMS",222,332,260,16,Teal);
                string[] roles={"Nurses","Doctors","Surgeons","Reception"};
                for(int i=0;i<4;i++)
                {
                    int y=351+i*42;
                    Text(roles[i],222,y+18,235);
                    Button("uniform/"+i+"/0","Male",518,y,149,36);
                    Button("uniform/"+i+"/1","Female",675,y,149,36);
                }
                return;
            }
            var shift=view.Shift;
            if(shift==null)
            {
                Text("Off duty",214,323,620,27,Teal,true);
                Text("Put on your uniform in the Eclipse locker room.",214,366,620,18,Ink,true);
                return;
            }
            Text(shift.Rank,222,219,396,22,Teal);
            Text(shift.Points+" pts   /   Goal "+shift.Goal,222,252,390);
            Box(645,209,200,64,Ink,true);
            if(!shift.End.HasValue) Text("OVERTIME",645,240,200,20,White,true);
            Text("SHIFT TASKS",222,303,260,16,Teal);
            Text(shift.Tasks.Count(t=>t.Done>=t.Total)+" of "+shift.Tasks.Length+" complete",659,303,184,16);
            int yRow=324;
            foreach(var task in shift.Tasks)
            {
                Box(220,yRow,608,55,White,true);
                Text(LshpShift.TaskName(task),233,yRow+27,320,19);
                Text(task.Done>=task.Total ? "Complete" : "Pending",566,yRow+27,124,17,Teal);
                Text(task.Done+" / "+task.Total,690,yRow+27,130,17,Ink,true);
                yRow+=63;
            }
        }

        void Imaging(string exam,string patient,bool scanning)
        {
            Text("PATIENT",221,171,300,16,Teal);
            Box(221,194,606,58,White,true);
            Text(patient ?? "No patient positioned",238,223,566,21);
            Box(221,274,606,163,Ink,true);
            Text(scanning ? "SCANNING" : patient==null ? "WAITING FOR PATIENT" : "READY",230,320,590,26,0x79e8bd,true);
            Text(patient==null ? "Position a patient on the "+exam+" table." :
                scanning ? "Keep the patient still." : "Check the patient's name before starting.",230,363,590,17,White,true);
            Button(patient==null ? null : scanning ? "exit" : "start",scanning ? "Cancel scan" : "Start scan",
                586,463,241,46,false,patient==null ? Face : scanning ? 0xe8aaa0 : 0x91d1aa);
        }
    }
}
