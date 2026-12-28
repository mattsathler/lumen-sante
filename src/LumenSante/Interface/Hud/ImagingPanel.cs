using System;
using GTA;
using GTA.Native;
using LemonUI.Menus;

namespace LumenSante.Interface
{
    internal enum ImagingMode { Mri, Xray }

    internal sealed class ImagingPanel
    {
        private readonly MenuHost host;
        private readonly NativeMenu menu;
        private readonly NativeItem command = new NativeItem("Start scan");
        private readonly NativeItem cancel = new NativeItem("Cancel scan", "Stop the exam and end the referral.");
        private readonly NativeStatsInfo scan = new NativeStatsInfo("Scan progress", 0);
        private bool activated;
        internal string CancelSource { get; private set; }

        internal ImagingPanel(MenuHost host)
        {
            this.host = host;
            menu = host.Register("Eclipse", "Diagnostic imaging");
            menu.CloseOnInvalidClick = false;
            host.Icons.Apply(command, "play_arrow", MenuTone.Positive);
            host.Icons.Apply(cancel, "close", MenuTone.Destructive);
            command.Panel = new NativeStatsPanel(new[] { scan });
            menu.Add(command);
            menu.Add(cancel);
            command.Activated += (sender, args) => activated = command.Enabled;
            cancel.Activated += (sender, args) => CancelSource = "cancel item";
            // Losing menu visibility is not a request to abandon the patient.
            menu.Closed += (sender, args) =>
            {
                if (host.Processing && !activated &&
                    Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, (int)Control.FrontendCancel))
                    CancelSource = "back control";
            };
        }

        internal bool Draw(string name, ImagingMode mode, bool scanning, int progress)
        {
            bool pressed = activated && !scanning;
            activated = false;
            bool running = scanning || pressed;
            string exam = mode == ImagingMode.Xray ? "X-ray" : "MRI";
            menu.Name=name;
            command.Enabled = !running;
            command.Title = running ? "Scanning" : "Start scan";
            scan.Value = Math.Min(100, Math.Max(0, progress));
            command.AltTitle = running ? scan.Value + "%" : exam;
            command.Description = exam + (running ? " in progress." : " ready. "+name+" positioned.");
            host.Present(menu);
            return pressed;
        }

        internal void Close()
        {
            menu.Visible = false;
            activated = false;
            CancelSource = null;
            command.Enabled = true;
            menu.SelectedIndex = 0;
        }
    }
}
