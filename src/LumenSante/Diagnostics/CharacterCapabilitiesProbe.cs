using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Web.Script.Serialization;
using GTA;
using GTA.Native;
using LumenSante.Runtime;

namespace LumenSante.Diagnostics
{
    // Read-only game queries. Does not request/start Online scripts, change models or write stats.
    internal sealed class CharacterCapabilitiesProbe
    {
        private readonly string directory;
        internal CharacterCapabilitiesProbe(string dataDirectory) => directory = Path.Combine(dataDirectory, "diagnostics");

        internal string Capture(string profileId = null, int? doctorBalance = null, object vehicleDiagnostics = null)
        {
            var report = new Dictionary<string, object>
            {
                ["CapturedAtUtc"] = DateTime.UtcNow.ToString("O"),
                ["ApiVersion"] = typeof(Script).Assembly.GetName().Version.ToString(),
                ["Runtime"] = RuntimeEnvironmentInfo.CaptureCurrent(typeof(Script).Assembly.GetName().Version,
                    typeof(CharacterCapabilitiesProbe).Assembly.GetName().Version).Describe(),
                ["LumenProfileId"] = profileId,
                ["LumenDoctorBalance"] = doctorBalance,
                ["LumenDoctorVehicle"] = vehicleDiagnostics,
                ["Scope"] = "Read-only snapshot. Does not prove creator support or native purchase compatibility."
            };
            Read(report, "GameVersion", () => Game.FileVersion.ToString());
            Read(report, "NetworkGameInProgress", () => Function.Call<bool>(Hash.NETWORK_IS_GAME_IN_PROGRESS));
            Read(report, "FrontendMenu", () => Function.Call<int>(Hash.GET_CURRENT_FRONTEND_MENU_VERSION));
            Read(report, "MainTransitionLoaded", () => Function.Call<bool>(Hash.HAS_SCRIPT_LOADED, "maintransition"));
            Read(report, "MainTransitionThreads", () => Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH,
                Function.Call<uint>(Hash.GET_HASH_KEY, "maintransition")));
            Read(report, "PlayerModel", () =>
            {
                var ped = Game.Player.Character;
                if (ped == null || !ped.Exists()) return "No player ped";
                return "0x" + unchecked((uint)ped.Model.Hash).ToString("X8", CultureInfo.InvariantCulture);
            });
            Read(report, "PlayerMoneyApi", () => Game.Player.Money);
            Read(report, "PlayerNameNative", () => Function.Call<string>(Hash.GET_PLAYER_NAME, Game.Player.Handle));
            Read(report, "PauseMenuActive", () => Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE));
            foreach (string stat in new[] { "SP0_TOTAL_CASH", "SP1_TOTAL_CASH", "SP2_TOTAL_CASH" })
                Read(report, stat, () => ReadIntStat(stat));
            Read(report, "VisibleBlips", CaptureBlips);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "character-probe-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".json");
            File.WriteAllText(path, new JavaScriptSerializer().Serialize(report));
            return path;
        }

        private static object ReadIntStat(string name)
        {
            using (var output = new OutputArgument())
            {
                bool success = Function.Call<bool>(Hash.STAT_GET_INT,
                    Function.Call<uint>(Hash.GET_HASH_KEY, name), output, -1);
                return success ? (object)output.GetResult<int>() : "Not available";
            }
        }

        private static object CaptureBlips()
        {
            var result = new List<object>();
            foreach (var blip in World.GetAllBlips())
            {
                try
                {
                    if (!blip.Exists()) continue;
                    var position = blip.Position;
                    result.Add(new Dictionary<string, object>
                    {
                        ["Handle"] = blip.Handle,
                        ["Sprite"] = (int)blip.Sprite,
                        ["Color"] = (int)blip.Color,
                        ["Alpha"] = blip.Alpha,
                        ["Display"] = Function.Call<int>(Hash.GET_BLIP_INFO_ID_DISPLAY, blip.Handle),
                        ["Type"] = Function.Call<int>(Hash.GET_BLIP_INFO_ID_TYPE, blip.Handle),
                        ["X"] = position.X,
                        ["Y"] = position.Y,
                        ["Z"] = position.Z
                    });
                }
                catch (Exception error)
                {
                    result.Add(new Dictionary<string, object> { ["Handle"] = blip.Handle, ["Error"] = error.Message });
                }
            }
            return result;
        }

        private static void Read(Dictionary<string, object> report, string name, Func<object> query)
        {
            try { report[name] = query(); }
            catch (Exception error) { report[name] = error.GetType().Name + ": " + error.Message; }
        }
    }
}
