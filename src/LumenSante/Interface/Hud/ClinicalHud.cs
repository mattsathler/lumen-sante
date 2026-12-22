using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using GTA;
using GTA.Native;
using GTA.UI;

namespace LumenSante.Interface
{
    internal sealed class ClinicalHud
    {
        const uint Ink = 0xff172955, Muted = 0xff485780, Purple = 0xff6943e8;
        const float Dy = 1f / 720f;
        readonly string assetDirectory, textureCache;
        readonly Action<string> log;
        readonly Dictionary<string, CustomSprite> icons = new Dictionary<string, CustomSprite>();
        readonly HashSet<string> unavailable = new HashSet<string>();
        float left, top, dx, displayedScore;
        float frameElapsed, displayedInteraction;
        int lastFrame;
        bool scoreInitialized;

        internal ClinicalHud(string root, Action<string> log)
        {
            assetDirectory = Path.Combine(root, "assets", "material-icons");
            textureCache = Path.Combine(root, "cache", "clinical-hud-icons");
            this.log = log;
        }

        internal void Clear()
        {
            icons.Clear();
            unavailable.Clear();
            scoreInitialized=false;
            displayedScore=displayedInteraction=frameElapsed=0;
            lastFrame=0;
        }

        void Rect(float x,float y,float w,float h,uint color)
        {
            Function.Call(Hash.DRAW_RECT,left+(x+w/2)*dx,top+(y+h/2)*Dy,w*dx,h*Dy,
                (color>>16)&255,(color>>8)&255,color&255,color>>24,false);
        }

        void Box(float x,float y,float w,float h,float radius,uint color)
        {
            float r = Math.Min(radius,Math.Min(w,h)/2);
            int steps = Math.Min(18,(int)Math.Ceiling(r*.84f));
            if (h > 2*r) Rect(x,y+r,w,h-2*r,color);
            float edge = 0;
            for (int i=1;i<=steps;i++)
            {
                float next = i == steps ? r : r*(1-(float)Math.Cos(i*Math.PI/(2*steps)));
                float offset = r-(edge+next)/2;
                float inset = r-(float)Math.Sqrt(Math.Max(0,r*r-offset*offset));
                Rect(x+inset,y+edge,w-2*inset,next-edge,color);
                Rect(x+inset,y+h-next,w-2*inset,next-edge,color);
                edge = next;
            }
        }

        static uint Alpha(uint color,float opacity)
        {
            uint alpha=(uint)Math.Max(0,Math.Min(255,((color>>24)&255)*opacity));
            return (color&0x00ffffff)|(alpha<<24);
        }

        void Text(string value,float x,float y,float scale,uint color,bool bold = false)
        {
            Function.Call(Hash.SET_TEXT_FONT,bold ? 4 : 0);
            Function.Call(Hash.SET_TEXT_SCALE,0f,scale);
            Function.Call(Hash.SET_TEXT_COLOUR,(color>>16)&255,(color>>8)&255,color&255,color>>24);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT,"STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,value);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT,left+x*dx,top+y*Dy,0);
        }

        void CenteredText(string value,float centerX,float y,float maxWidth,float scale,uint color,bool bold = false)
        {
            Function.Call(Hash.SET_TEXT_FONT,bold ? 4 : 0);
            Function.Call(Hash.SET_TEXT_SCALE,0f,scale);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_GET_SCREEN_WIDTH_OF_DISPLAY_TEXT,"STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,value);
            float measured=Function.Call<float>(Hash.END_TEXT_COMMAND_GET_SCREEN_WIDTH_OF_DISPLAY_TEXT,true);
            float available=maxWidth*dx;
            if(measured>available && measured>0)
            {
                scale*=available/measured;
                measured=available;
            }
            Function.Call(Hash.SET_TEXT_SCALE,0f,scale);
            Function.Call(Hash.SET_TEXT_COLOUR,(color>>16)&255,(color>>8)&255,color&255,color>>24);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT,"STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,value);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT,left+centerX*dx-measured/2,top+y*Dy,0);
        }

        void Icon(string name,float x,float y,float size)
        {
            if(unavailable.Contains(name)) return;
            if(!icons.TryGetValue(name,out var sprite))
            {
                string source=Path.Combine(assetDirectory,name+".png");
                if(!File.Exists(source))
                {
                    unavailable.Add(name);
                    log("Clinical HUD material icon missing: "+source);
                    return;
                }
                try
                {
                    string safe=HudTextureFiles.Prepare(source,textureCache);
                    sprite=new CustomSprite(safe,SizeF.Empty,PointF.Empty,Color.White);
                    icons.Add(name,sprite);
                }
                catch(Exception error) when(error is IOException || error is ArgumentException ||
                    error is UnauthorizedAccessException || error is System.Runtime.InteropServices.ExternalException ||
                    error is OutOfMemoryException)
                {
                    unavailable.Add(name);
                    log("Clinical HUD material icon unavailable: "+name+": "+error.Message);
                    return;
                }
            }
            var resolution=Screen.Resolution;
            sprite.Position=new PointF((left+x*dx)*resolution.Width,(top+y*Dy)*resolution.Height);
            sprite.Size=new SizeF(size*dx*resolution.Width,size*Dy*resolution.Height);
            sprite.Draw();
        }

        void Header(ClinicalCareer c,TimeSpan remaining)
        {
            Box(12,0,296,42,21,0xfaf0f4ff);
            Box(24,10,21,21,11,0xff6943e8);
            Icon("work",27,13,15);
            Text(c.Extra ? "Hora Extra" : "Fim do plantão em",54,3,.35f,Muted,true);
            if (!c.Extra) Text(remaining.ToString(@"hh\:mm\:ss"),165,3,.35f,Ink,true);
            Text(c.Points+" pts",244,3,.35f,Purple,true);
            Box(54,27,237,5,2.5f,0xffc6cfe6);
            float goal=Math.Max(c.PeakPoints,ClinicalCareer.ScoreGoal);
            float target=Math.Max(0,Math.Min(1,c.Points/(float)goal));
            int tick=Game.GameTime;
            frameElapsed=lastFrame==0 ? 0 : Math.Max(0,Math.Min(.25f,(tick-lastFrame)/1000f));
            lastFrame=tick;
            if(!scoreInitialized) { displayedScore=target; scoreInitialized=true; }
            else displayedScore+=(target-displayedScore)*(1-(float)Math.Exp(-frameElapsed*7.5f));
            float width=237f*displayedScore;
            if(width>0.35f) Box(54,27,width,5,2.5f,Purple);
        }

        static string IconName(ClinicalBoardTask task,bool completed)
        {
            return completed || (task!=null && task.Done>=task.Total) ? "check_circle" : "grain";
        }

        void Row(int index,ClinicalBoardTask task,bool current,float interactionProgress,float completionFill=0f,float opacity=1f)
        {
            float y=96+index*42+(1-opacity)*8;
            bool done=task.Done>=task.Total;
            uint background=current ? 0xffc4e2f9 : 0xd7ffffff;
            if(completionFill>0 || done) background=0xffd8f5e9;
            Box(9,y,302,39,8,Alpha(background,opacity));
            if(current && completionFill<=0) Box(9,y+3,3,32,1.5f,Alpha(Purple,opacity));
            uint badge=completionFill>0 || done ? 0xff219680 : current ? Purple : 0xff9da8c6;
            Box(18,y+9,20,20,10,Alpha(badge,opacity));
            if(opacity>.4f) Icon(IconName(task,completionFill>0 || done),20,y+11,16);
            CenteredText(task.Title,160,y+3,244,.31f,Alpha(current ? Ink : Muted,opacity),true);
            CenteredText(done || completionFill>0 ? "[1/1] Concluída" : "[0/1]",160,y+19,244,.26f,
                Alpha(done || completionFill>0 ? 0xff11725e : Muted,opacity),true);
            Box(22,y+34,276,3,1.5f,Alpha(0xffc6cfe6,opacity));
            float progress=completionFill>0 ? completionFill : current ? interactionProgress : 0;
            float fill=276*Math.Max(0,Math.Min(1,progress));
            if(fill>.35f) Box(22,y+34,fill,3,1.5f,Alpha(completionFill>0 || done ? 0xff219680 : Purple,opacity));
        }

        internal void Draw(ClinicalCareer c,TimeSpan remaining,ClinicalBoardTask[] tasks,int selected,
            float interactionProgress,ClinicalBoardTask completedTask,int completedIndex,float completionProgress)
        {
            var resolution=Screen.Resolution;
            dx=Dy*resolution.Height/resolution.Width;
            float margin=(1-Function.Call<float>(Hash.GET_SAFE_ZONE_SIZE))*.5f;
            left=1-margin-332*dx;
            top=margin+12*Dy;
            Header(c,remaining);
            int visible=Math.Min(3,tasks?.Length ?? 0);
            int rows=Math.Max(1,visible);
            Box(0,50,320,56+rows*42,15,0xf5e7ecfa);
            Box(14,59,24,24,5,Purple);
            Icon("work",18,63,16);
            Text("Tarefas",48,56,.49f,Ink,true);
            Text(ClinicalCareer.Titles[c.Rank],123,62,.28f,Muted);
            Box(242,61,62,20,10,0xffdeddf9);
            CenteredText(selected>=0 ? "PRONTA" : "EM ANDAMENTO",273,65,58,.20f,0xff5836c5,true);
            if(visible==0)
            {
                displayedInteraction+=(0-displayedInteraction)*(1-(float)Math.Exp(-frameElapsed*15f));
                Row(0,new ClinicalBoardTask { Kind="work",Title="Plantão em andamento" },false,0);
                return;
            }
            float targetInteraction=selected>=0 && completionProgress<=0 ? Math.Max(0,Math.Min(1,interactionProgress)) : 0;
            displayedInteraction+=(targetInteraction-displayedInteraction)*(1-(float)Math.Exp(-frameElapsed*15f));
            for(int i=0;i<visible;i++)
            {
                if(completedTask!=null && i==completedIndex && completionProgress>0)
                {
                    float fade=completionProgress<.68f ? 1f : Math.Max(0,1-(completionProgress-.68f)/.32f);
                    float fill=Math.Min(1,(1-completionProgress)/.34f);
                    Row(i,completedTask,false,0,fill,fade);
                }
                else Row(i,tasks[i],i==selected,i==selected ? displayedInteraction : 0);
            }
        }
    }
}
