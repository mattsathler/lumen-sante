using System;
using LumenSante.Persistence;

namespace LumenSante.Apps
{
    internal sealed class LshpView : IPhoneAppView
    {
        internal const int TabTop = 100, TabHeight = 44;
        internal readonly bool Settings;
        internal readonly LshpShift Shift;
        internal const int LimitTop = 202, FrequencyTop = 316, UniformTop = 422, Pitch = 58;
        internal const int MaleLeft = 146, FemaleLeft = 244, ButtonWidth = 92;
        internal readonly int Limit;
        internal readonly CalloutFrequency Frequency;
        internal readonly int? Interval;

        internal LshpView(IHealthSettings settings, bool showSettings, LshpShift shift)
        {
            Settings = showSettings;
            Shift = shift;
            Limit = settings.PatientLimit;
            Frequency = settings.Frequency;
            Interval = settings.CalloutIntervalMinutes;
        }
    }

    internal sealed class LshpController
    {
        readonly HealthSettings settings;
        readonly Action<StaffUniform> edit;

        internal LshpController(HealthSettings settings, Action<StaffUniform> edit)
        {
            this.settings = settings;
            this.edit = edit;
        }

        internal bool CanAdjust(int delta)
        {
            int value = settings.PatientLimit + delta;
            return value >= (settings.ActiveVisits?.Invoke() ?? 0) && value <= HealthSettings.Maximum;
        }

        internal bool AdjustLimit(int delta) => CanAdjust(delta) && settings.SetLimit(settings.PatientLimit + delta);
        internal bool ChangeFrequency(CalloutFrequency value) => settings.SetFrequency(value);
        internal void EditUniform(StaffRole role, bool female) => edit(new StaffUniform(role, female));
    }

    internal sealed class LshpApp : IPhoneApp
    {
        readonly HealthSettings settings;
        readonly LshpController actions;
        private string doctor;
        public string Id => "lshp";
        public string Name => "LSHP";
        public PhoneDialogs Dialogs { get; } = new PhoneDialogs();
        public IPhoneAppView View { get; private set; }

        internal LshpApp(HealthSettings settings, Action<StaffUniform> edit)
        {
            this.settings = settings;
            actions = new LshpController(settings, edit);
        }

        public void Open(PhoneAppContext context)
        {
            Close();
            if (settings == null || settings.Owner == null || context.DoctorId != settings.Owner)
                throw new InvalidOperationException("LSHP unavailable for this doctor.");
            doctor = context.DoctorId;
            View = new LshpView(settings, false, context.Shift);
            if (settings.Warning != null) Dialogs.Show("LSHP data", settings.Warning);
        }

        public void Update(PhoneAppContext context)
        {
            if (doctor == null) return;
            if (context.DoctorId != doctor || doctor != settings.Owner) { Close(); return; }
            var view = (LshpView)View;
            if (context.Shift != view.Shift) View = new LshpView(settings, view.Settings, context.Shift);
        }

        public bool HandleInput(PhoneAppInput input)
        {
            if (doctor == null || doctor != settings.Owner) return false;
            if (Dialogs.Current != null) return Dialogs.Handle(input);
            if (input.ScrollDirection != 0 || input.X < 20 || input.X >= 340) return false;
            var view = (LshpView)View;
            if (input.Y >= LshpView.TabTop && input.Y < LshpView.TabTop + LshpView.TabHeight)
            {
                bool showSettings = input.X >= 180;
                if (showSettings != view.Settings) View = new LshpView(settings, showSettings, view.Shift);
                return true;
            }
            if (!view.Settings) return false;
            bool Hit(int top) => input.Y >= top && input.Y < top + 56;
            bool saved;
            if (Hit(LshpView.LimitTop))
            {
                if (input.X >= 76 && input.X < 284) return false;
                int delta = input.X < 76 ? -1 : 1;
                if (!actions.CanAdjust(delta)) return false;
                saved = actions.AdjustLimit(delta);
            }
            else if (Hit(LshpView.FrequencyTop))
                saved = actions.ChangeFrequency((CalloutFrequency)(int)((input.X - 20) / 80));
            else
            {
                foreach (StaffRole role in Enum.GetValues(typeof(StaffRole)))
                {
                    if (!Hit(LshpView.UniformTop + (int)role * LshpView.Pitch)) continue;
                    bool female = input.X >= LshpView.FemaleLeft;
                    int left = female ? LshpView.FemaleLeft : LshpView.MaleLeft;
                    if (input.X < left || input.X >= left + LshpView.ButtonWidth) return false;
                    actions.EditUniform(role, female);
                    return true;
                }
                return false;
            }
            if (saved) View = new LshpView(settings, true, view.Shift);
            else Dialogs.Show("Save failed", "Check the LSHP file version and write permissions.");
            return true;
        }

        public void Back() => doctor = null;
        public void Close()
        {
            doctor = null;
            View = null;
            Dialogs.Clear();
        }
        public void Dispose() => Close();
    }
}
