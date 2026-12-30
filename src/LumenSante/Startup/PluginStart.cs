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
        private StartupFlow flow;
        private readonly CharacterSessionStore store;
        private readonly Action<string> log;
        private readonly Func<string,CharacterLocation,CharacterLocation> exterior;

        internal PluginStart(string root, Func<CharacterLocation, bool, bool> prepareArrival = null,
            Func<string,CharacterLocation,CharacterLocation> exterior = null)
        {
            this.exterior=exterior;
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
            store = new CharacterSessionStore(root, log);
            flow = new StartupFlow(new NativeStartupWorld(), store,
                () => CharacterServices.Provider, log, prepareArrival: prepareArrival, exterior: exterior);
        }

        internal void Update() => flow.Update(clock.ElapsedMilliseconds);
        internal bool SessionReady => flow.SessionReady;
        internal bool CanOpenCharacterMenu => flow.State == StartupFlow.Phase.Finished;
        internal bool ForgetCharacter(string id) => store.ForgetCharacter(id);
        internal void Select(string id, bool returnFromEditor = false, bool restoreCharacter = true)
        {
            if (!CanOpenCharacterMenu) return;
            flow.Dispose();
            flow = new StartupFlow(new NativeStartupWorld(returnFromEditor), store, () => CharacterServices.Provider,
                log, id, returnFromEditor, restoreCharacter, exterior: exterior);
        }
        public void Dispose()
        {
            log("Unload requested (reload or abort). This event alone does not indicate a failure.");
            flow.Dispose();
            log("Unload completed.");
        }
    }
}
