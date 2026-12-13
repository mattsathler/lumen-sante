using System.Globalization;
using GTA.Native;

namespace LumenSante.Interface
{
    internal static class DoctorWalletHud
    {
        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("pt-BR");

        internal static void Draw(int balance)
        {
            if (Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) || Function.Call<bool>(Hash.IS_HUD_HIDDEN)) return;
            // Hide the Story Mode cash ticker while the doctor wallet is active.
            Function.Call(Hash.HIDE_HUD_COMPONENT_THIS_FRAME, 3);
            Function.Call(Hash.HIDE_HUD_COMPONENT_THIS_FRAME, 4);
            Function.Call(Hash.HIDE_HUD_COMPONENT_THIS_FRAME, 13);

            Function.Call(Hash.DRAW_RECT, .255f, .905f, .14f, .041f, 18, 18, 24, 190, false);
            Function.Call(Hash.SET_TEXT_FONT, 0);
            Function.Call(Hash.SET_TEXT_SCALE, 0f, .30f);
            Function.Call(Hash.SET_TEXT_COLOUR, 255, 255, 255, 255);
            Function.Call(Hash.SET_TEXT_OUTLINE);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME,
                "$" + balance.ToString("N0", CurrencyCulture));
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, .19f, .892f, 0);
        }
    }
}
