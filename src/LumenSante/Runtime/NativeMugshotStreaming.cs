using GTA.Native;

namespace LumenSante.Runtime
{
    internal sealed class NativeMugshotStreaming : IMugshotStreaming
    {
        // Interior lookup anchor from Enhanced maintransition; distinct from the preview ped's position.
        private const float X = 399.9f, Y = -998.7f, Z = -100f;
        public int FindInterior()
        {
            int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, X, Y, Z, "v_mugshot");
            return Function.Call<bool>(Hash.IS_VALID_INTERIOR, id) ? id : 0;
        }
        public bool Disabled(int id) => Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id);
        public bool Capped(int id) => Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id);
        public void Disable(int id, bool value) => Function.Call(Hash.DISABLE_INTERIOR, id, value);
        public void Cap(int id, bool value) => Function.Call(Hash.CAP_INTERIOR, id, value);
        public void Pin(int id) => Function.Call(Hash.PIN_INTERIOR_IN_MEMORY, id);
        public void Unpin(int id) => Function.Call(Hash.UNPIN_INTERIOR, id);
        public void Refresh(int id) => Function.Call(Hash.REFRESH_INTERIOR, id);
        public bool Ready(int id) => Function.Call<bool>(Hash.IS_INTERIOR_READY, id);
        public bool SceneActive => Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_ACTIVE);
        public bool Switching => Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
        public bool SceneLoaded => Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED);
        public bool StartScene() => Function.Call<bool>(Hash.NEW_LOAD_SCENE_START_SPHERE, X, Y, Z, 60f, 0);
        public void StopScene() => Function.Call(Hash.NEW_LOAD_SCENE_STOP);
    }
}
