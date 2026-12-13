using System;
using System.IO;
using GTA;
using LumenSante.Startup;

namespace LumenSante
{
    public sealed class Plugin : Script
    {
        private readonly PluginStart pluginStart;

        public Plugin()
        {
            Interval = 100;
            pluginStart = new PluginStart(Path.Combine(BaseDirectory, "LumenSante"));
            Tick += OnTick;
            Aborted += OnAborted;
        }

        private void OnTick(object sender, EventArgs args) => pluginStart.Update();

        private void OnAborted(object sender, EventArgs args) => pluginStart.Dispose();
    }
}
