using System.Globalization;
using GTA;
using GTA.Native;

namespace LumenSante.Runtime
{
    internal static class PauseIdentityHeader
    {
        internal static bool Update(string doctorName, int? balance)
        {
            if (string.IsNullOrWhiteSpace(doctorName) || !balance.HasValue ||
                !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE)) return false;
            if (!Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD_ON_FRONTEND_HEADER, "SET_HEADING_DETAILS")) return false;
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, doctorName);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING,
                "HORA " + Function.Call<int>(Hash.GET_CLOCK_HOURS).ToString("00") + ":" +
                Function.Call<int>(Hash.GET_CLOCK_MINUTES).ToString("00"));
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING,
                "LUMEN $" + balance.Value.ToString("N0", CultureInfo.GetCultureInfo("pt-BR")));
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, true);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
            return true;
        }
    }
}
