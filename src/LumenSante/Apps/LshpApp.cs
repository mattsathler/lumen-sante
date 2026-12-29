using System;
using LumenSante.Persistence;

namespace LumenSante.Apps
{
    internal sealed class LshpView : IPhoneAppView
    {
        internal const int TabTop = 100, TabHeight = 44;
        internal readonly bool Settings, Notifications;
        internal readonly DischargeNotice[] Notices;
        internal const int NoticeHeight=96, VisibleNotices=5;
        internal readonly LshpShift Shift;
        internal const int LimitTop = 194, ClinicQueueTop = 296, FrequencyTop = 398, UniformTop = 500, Pitch = 56;
        internal const int ContentTop = TabTop + TabHeight, ContentBottom = 646;
        internal const int MaxScroll = UniformTop + 4 * Pitch + 16 - ContentBottom;
        internal readonly int Scroll;
        internal const int MaleLeft = 146, FemaleLeft = 244, ButtonWidth = 92;
        internal readonly int Limit;
        internal readonly int ClinicQueueSize;
        internal readonly CalloutFrequency Frequency;
        internal readonly int? Interval;

        internal LshpView(IHealthSettings settings,bool showSettings,LshpShift shift,int scroll=0,bool notifications=false)
        {
            Notifications=notifications;
            Notices=(settings as HealthSettings)?.Notices ?? Array.Empty<DischargeNotice>();
            int max=notifications ? Math.Max(0,Notices.Length-VisibleNotices) : MaxScroll;
            Scroll=Math.Max(0,Math.Min(max,scroll));
            Settings = showSettings;
            Shift = shift;
            Limit = settings.PatientLimit;
            ClinicQueueSize = settings.ClinicQueueSize;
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
            return value >= 0 && value <= HealthSettings.Maximum;
        }

        internal bool AdjustLimit(int delta) => CanAdjust(delta) && settings.SetLimit(settings.PatientLimit + delta);
        internal bool CanAdjustClinicQueue(int delta) => settings.ClinicQueueSize + delta >= 0 &&
            settings.ClinicQueueSize + delta <= HealthSettings.ClinicQueueMaximum;
        internal bool AdjustClinicQueue(int delta) => CanAdjustClinicQueue(delta) &&
            settings.SetClinicQueueSize(settings.ClinicQueueSize + delta);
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
            if(context.Shift!=view.Shift || settings.Notices!=view.Notices)
                View=new LshpView(settings,view.Settings,context.Shift,view.Scroll,view.Notifications);
        }

        public bool HandleInput(PhoneAppInput input)
        {
            if (doctor == null || doctor != settings.Owner) return false;
            if (Dialogs.Current != null) return Dialogs.Handle(input);
            var view = (LshpView)View;
            if (input.ScrollDirection != 0)
            {
                if(!view.Settings && !view.Notifications) return false;
                int amount=view.Notifications ? 1 : LshpView.Pitch;
                var next=new LshpView(settings,view.Settings,view.Shift,view.Scroll+input.ScrollDirection*amount,view.Notifications);
                if (next.Scroll == view.Scroll) return false;
                View = next;
                return true;
            }
            if (input.X < 20 || input.X >= 340) return false;
            if (input.Y >= LshpView.TabTop && input.Y < LshpView.TabTop + LshpView.TabHeight)
            {
                bool showSettings=input.X>=248;
                bool notifications=input.X>=108 && !showSettings;
                if(showSettings!=view.Settings || notifications!=view.Notifications)
                    View=new LshpView(settings,showSettings,view.Shift,0,notifications);
                return true;
            }
            if (!view.Settings || input.Y < LshpView.ContentTop || input.Y >= LshpView.ContentBottom) return false;
            var y = input.Y + view.Scroll;
            bool Hit(int top) => y >= top && y < top + LshpView.Pitch;
            bool saved;
            if (Hit(LshpView.LimitTop))
            {
                if (input.X >= 76 && input.X < 284) return false;
                int delta = input.X < 76 ? -1 : 1;
                if (!actions.CanAdjust(delta)) return false;
                saved = actions.AdjustLimit(delta);
            }
            else if (Hit(LshpView.ClinicQueueTop))
            {
                if (input.X >= 76 && input.X < 284) return false;
                int delta = input.X < 76 ? -1 : 1;
                if (!actions.CanAdjustClinicQueue(delta)) return false;
                saved = actions.AdjustClinicQueue(delta);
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
            if (saved) View = new LshpView(settings, true, view.Shift, view.Scroll);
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
