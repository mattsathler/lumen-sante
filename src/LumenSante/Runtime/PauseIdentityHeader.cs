using System.Globalization;
using GTA;
using GTA.Native;

namespace LumenSante.Runtime
{
    internal static class PauseIdentityHeader
    {
        internal static void Update(string doctorName)
        {
            if (string.IsNullOrWhiteSpace(doctorName) || !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE)) return;
            // The user chose Michael's existing Story Mode balance. Read it; never write a stat.
            int michaelCash;
            using (var output = new OutputArgument())
            {
                if (!Function.Call<bool>(Hash.STAT_GET_INT,
                    Function.Call<uint>(Hash.GET_HASH_KEY, "SP0_TOTAL_CASH"), output, -1)) return;
                michaelCash = output.GetResult<int>();
            }
            if (!Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD_ON_FRONTEND_HEADER, "SET_HEADING_DETAILS")) return;
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING, doctorName);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING,
                "HORA " + Function.Call<int>(Hash.GET_CLOCK_HOURS).ToString("00") + ":" +
                Function.Call<int>(Hash.GET_CLOCK_MINUTES).ToString("00"));
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING,
                "DINHEIRO $" + michaelCash.ToString("N0", CultureInfo.GetCultureInfo("pt-BR")));
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL, true);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }
    }
}
