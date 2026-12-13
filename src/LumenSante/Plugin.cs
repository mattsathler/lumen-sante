using System;
using System.Windows.Forms;
using GTA;

namespace LumenSante
{
    public sealed class Plugin : Script
    {
        private readonly ShiftStart shiftStart = new ShiftStart();

        public Plugin()
        {
            Interval = 100;
            Tick += OnTick;
            KeyDown += OnKeyDown;
        }

        private void OnTick(object sender, EventArgs args) => shiftStart.Update();

        private void OnKeyDown(object sender, KeyEventArgs args) => shiftStart.HandleKey(args.KeyCode);
    }
}
