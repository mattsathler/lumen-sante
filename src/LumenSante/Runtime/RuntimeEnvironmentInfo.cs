using System;
using System.Diagnostics;
using System.IO;

namespace LumenSante.Runtime
{
    internal sealed class RuntimeEnvironmentInfo
    {
        private RuntimeEnvironmentInfo(string edition, string executablePath, string gameBuild, Version apiVersion, Version runtimeVersion, Version pluginVersion)
        {
            Edition = edition;
            ExecutablePath = executablePath;
            GameBuild = gameBuild;
            ApiVersion = apiVersion ?? new Version(0, 0);
            RuntimeVersion = runtimeVersion ?? new Version(0, 0);
            PluginVersion = pluginVersion ?? new Version(0, 0);
        }

        internal string Edition { get; }
        internal string ExecutablePath { get; }
        internal string GameBuild { get; }
        internal Version ApiVersion { get; }
        internal Version RuntimeVersion { get; }
        internal Version PluginVersion { get; }
        internal bool MeetsMinimumApi => ApiVersion.Major == 3 && ApiVersion.Minor >= 9;
        internal bool MeetsMinimumRuntime => RuntimeVersion >= new Version(3, 9, 0, 6);
        internal bool CanInitialize => MeetsMinimumApi && MeetsMinimumRuntime;

        internal static RuntimeEnvironmentInfo CaptureCurrent(Version apiVersion, Version pluginVersion)
        {
            try
            {
                using (var process = Process.GetCurrentProcess())
                {
                    string path = process.MainModule?.FileName;
                    string build = string.IsNullOrWhiteSpace(path) ? "unknown" : FileVersionInfo.GetVersionInfo(path).FileVersion;
                    string runtimePath = string.IsNullOrWhiteSpace(path) ? null : Path.Combine(Path.GetDirectoryName(path), "ScriptHookVDotNet.asi");
                    Version runtimeVersion = File.Exists(runtimePath)
                        ? ParseVersion(FileVersionInfo.GetVersionInfo(runtimePath).FileVersion)
                        : new Version(0, 0);
                    return Create(path, build, apiVersion, runtimeVersion, pluginVersion);
                }
            }
            catch
            {
                return Create(null, "unknown", apiVersion, new Version(0, 0), pluginVersion);
            }
        }

        internal static RuntimeEnvironmentInfo Create(string executablePath, string gameBuild, Version apiVersion, Version runtimeVersion, Version pluginVersion)
        {
            string fileName = string.IsNullOrWhiteSpace(executablePath) ? string.Empty : Path.GetFileName(executablePath);
            string edition = "Unknown";
            if (string.Equals(fileName, "GTA5_Enhanced.exe", StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(gameBuild) && gameBuild.StartsWith("1.0.1158.", StringComparison.Ordinal)))
                edition = "Enhanced";
            else if (!string.IsNullOrWhiteSpace(gameBuild) && gameBuild.StartsWith("1.0.3889.", StringComparison.Ordinal))
                edition = "Legacy";

            return new RuntimeEnvironmentInfo(edition, executablePath ?? "unknown", gameBuild ?? "unknown", apiVersion, runtimeVersion, pluginVersion);
        }

        private static Version ParseVersion(string value) => Version.TryParse(value, out var version) ? version : new Version(0, 0);

        internal string Describe()
        {
            return "Edition=" + Edition + "; GameBuild=" + GameBuild + "; Executable=" + ExecutablePath +
                "; SHVDNApi=" + ApiVersion + "; SHVDNAsi=" + RuntimeVersion + "; Plugin=" + PluginVersion +
                "; ApiMinimumMet=" + MeetsMinimumApi + "; RuntimeMinimumMet=" + MeetsMinimumRuntime +
                "; RuntimeInGameValidated=False";
        }
    }
}
