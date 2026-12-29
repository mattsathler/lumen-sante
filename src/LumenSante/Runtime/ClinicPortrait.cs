using System.Drawing;
using GTA;
using GTA.Native;

namespace LumenSante.Runtime
{
    internal sealed class ClinicPortrait
    {
        string texture;
        int head=-1,modelHandle,retry;

        internal bool Ready => texture!=null;
        internal void Update(int handle)
        {
            if(handle!=modelHandle) ReleasePhoto();
            if(handle==0 || texture!=null) return;
            int now=Game.GameTime;
            if(head<0 && now>=retry)
            {
                modelHandle=handle;
                head=Function.Call<int>(Hash.REGISTER_PEDHEADSHOT,handle);
                retry=now+4000;
            }
            if(head<0) return;
            if(Function.Call<bool>(Hash.IS_PEDHEADSHOT_VALID,head) && Function.Call<bool>(Hash.IS_PEDHEADSHOT_READY,head))
            {
                var name=Function.Call<string>(Hash.GET_PEDHEADSHOT_TXD_STRING,head);
                if(!string.IsNullOrWhiteSpace(name)) texture=name;
                else if(now>=retry) ReleasePhoto();
            }
            else if(now>=retry) ReleasePhoto();
        }

        internal void ReleasePhoto()
        {
            if(head>=0) Function.Call(Hash.UNREGISTER_PEDHEADSHOT,head);
            head=-1;
            texture=null;
            modelHandle=retry=0;
        }

        internal void DrawPhoto(Rectangle rect,float left,float top,float dx,float dy)
        {
            if(texture==null) return;

            const float scale=Interface.ClinicDesktop.Scale;
            Function.Call(Hash.DRAW_SPRITE,texture,texture,left+(rect.X+78*scale)*dx,top+(rect.Y+117*scale)*dy,
                104*scale*dx,104*scale*dy,0f,255,255,255,255,false,0);
        }
    }
}
