using GTA.Native;

namespace LumenSante.Runtime
{
    internal sealed class NativeInteriorStreaming : IInteriorStreaming
    {
        // Interior lookup anchor from Enhanced maintransition; distinct from the preview ped's position.
        private readonly float X, Y, Z;
        private readonly float[] entry;
        private readonly bool stilt;
        internal NativeInteriorStreaming()
        { X = 399.9f; Y = -998.7f; Z = -100f; }
        internal NativeInteriorStreaming(Persistence.InteriorLayout layout)
        {
            entry = layout.Entry;
            stilt = layout.Id=="stilt";
            var probe = layout.Probe;
            X = probe[0]; Y = probe[1]; Z = probe[2];
        }
        public int FindInterior()
        {
            if (stilt)
            {
                // mpApartment, CH2_05E: use the actual MLO origin as well as the walkable point.
                const string type="apa_v_mp_stilts_b";
                int house=Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE,X,Y,Z,type);
                if (house==0) house=Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE,
                    -166.432373f,481.537048f,136.2436f,type);
                if (house!=0 && Function.Call<bool>(Hash.IS_VALID_INTERIOR,house)) return house;
            }
            int id = entry == null
                ? Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, X, Y, Z, "v_mugshot")
                : Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, X, Y, Z);
            if (id != 0 && Function.Call<bool>(Hash.IS_VALID_INTERIOR, id)) return id;
            if (entry == null) return 0;
            id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, entry[0], entry[1], entry[2]);
            return id != 0 && Function.Call<bool>(Hash.IS_VALID_INTERIOR, id) ? id : 0;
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
