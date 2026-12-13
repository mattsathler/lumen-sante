using System;
using System.Diagnostics;
using System.IO;
using LumenSante.Persistence;
using LumenSante.Runtime;

namespace LumenSante.Startup
{
    internal sealed class PluginStart : IDisposable
    {
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly StartupFlow flow;
        private readonly Action<string> log;

        internal PluginStart(string root)
        {
            // The host's Script.BaseDirectory remains valid even for shadow-loaded assemblies.
            log = message =>
            {
                try
                {
                    Directory.CreateDirectory(root);
                    File.AppendAllText(Path.Combine(root, "startup.log"), DateTime.UtcNow.ToString("O") + " " + message + Environment.NewLine);
                }
                catch { /* Logging must not strand an active native transition. */ }
            };
            log("Loaded " + typeof(PluginStart).Assembly.GetName().Version + "; API=" +
                typeof(GTA.Script).Assembly.GetName().Version + "; data=" + root);
            flow = new StartupFlow(new NativeStartupWorld(), new CharacterSessionStore(root, log),
                () => CharacterServices.Provider, log);
        }

        internal void Update() => flow.Update(clock.ElapsedMilliseconds);
        public void Dispose()
        {
            log("Unload requested (reload or abort). This event alone does not indicate a failure.");
            flow.Dispose();
            log("Unload completed.");
        }
    }
}
