using GTA.Native;

namespace LumenSante.Interface
{
    internal static class DoctorWalletHud
    {
        internal static void SuppressStoryMoney()
        {
            if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) || Function.Call<bool>(Hash.IS_HUD_HIDDEN)) return;
            Function.Call(Hash.HIDE_HUD_COMPONENT_THIS_FRAME, 3);
            Function.Call(Hash.HIDE_HUD_COMPONENT_THIS_FRAME, 4);
            Function.Call(Hash.HIDE_HUD_COMPONENT_THIS_FRAME, 13);
        }
    }
}
