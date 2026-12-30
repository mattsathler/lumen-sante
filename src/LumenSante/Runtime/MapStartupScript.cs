using System;
using GTA;
using GTA.Native;
using LumenSante.Startup;

namespace LumenSante.Runtime
{
    // ON_ENTER_MP can exceed the normal five-second tick budget. Keep the main
    // gameplay script on the default watchdog and isolate this one native call.
    [ScriptAttributes(NativeCallResetsTimeout=AbortScriptMode.On)]
    public sealed class MapStartupScript : Script
    {
        internal static MapStartup Pending;

        public MapStartupScript() { Tick+=Load; }

        private void Load(object sender, EventArgs args)
        {
            var request=Pending;
            if (request==null) return;
            Pending=null;
            Tick-=Load;
            request.Run(
                ()=>Function.Call<bool>(Hash.IS_IPL_ACTIVE,"apa_ch2_05e_interior_0_v_mp_stilts_b_milo_"),
                ()=>Function.Call(Hash.ON_ENTER_MP));
        }
    }
}
