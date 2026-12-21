using System;
using LumenSante.Persistence;

namespace LumenSante.Apps
{
    internal sealed class LshpView : IPhoneAppView
    {
        internal const int LimitTop = 202, FrequencyTop = 316, UniformTop = 422, Pitch = 72;
        internal const int MaleLeft = 146, FemaleLeft = 244, ButtonWidth = 92;
        internal readonly int Limit;
        internal readonly CalloutFrequency Frequency;
        internal readonly int? Interval;

        internal LshpView(IHealthSettings settings)
        {
            Limit = settings.PatientLimit;
            Frequency = settings.Frequency;
            Interval = settings.CalloutIntervalMinutes;
        }
    }

    internal sealed class LshpApp : IPhoneApp
    {
        private readonly HealthSettings settings;
        private readonly Action<StaffUniform> edit;
        private string doctor;
        public string Id => "lshp";
        public string Name => "LSHP";
        public PhoneDialogs Dialogs { get; } = new PhoneDialogs();
        public IPhoneAppView View { get; private set; }

        internal LshpApp(HealthSettings settings, Action<StaffUniform> edit)
        {
            this.settings = settings;
            this.edit = edit;
        }

        public void Open(PhoneAppContext context)
        {
            Close();
            if (settings == null || settings.Owner == null || context.DoctorId != settings.Owner)
                throw new InvalidOperationException("LSHP indisponível para este médico.");
            doctor = context.DoctorId;
            View = new LshpView(settings);
            if (settings.Warning != null) Dialogs.Show("Dados da LSHP", settings.Warning);
        }

        public void Update(PhoneAppContext context)
        {
            if (doctor != null && (context.DoctorId != doctor || doctor != settings.Owner)) Close();
        }

        public bool HandleInput(PhoneAppInput input)
        {
            if (doctor == null || doctor != settings.Owner) return false;
            if (Dialogs.Current != null) return Dialogs.Handle(input);
            if (input.ScrollDirection != 0 || input.X < 20 || input.X >= 340) return false;
            bool Hit(int top) => input.Y >= top && input.Y < top + 56;
            bool saved;
            if (Hit(LshpView.LimitTop))
            {
                if (input.X >= 76 && input.X < 284) return false;
                int value = settings.PatientLimit + (input.X < 76 ? -1 : 1);
                if (value < 0 || value > HealthSettings.Maximum) return false;
                saved = settings.SetLimit(value);
            }
            else if (Hit(LshpView.FrequencyTop))
                saved = settings.SetFrequency((CalloutFrequency)(int)((input.X - 20) / 80));
            else
            {
                foreach (StaffRole role in Enum.GetValues(typeof(StaffRole)))
                {
                    if (!Hit(LshpView.UniformTop + (int)role * LshpView.Pitch)) continue;
                    bool female = input.X >= LshpView.FemaleLeft;
                    int left = female ? LshpView.FemaleLeft : LshpView.MaleLeft;
                    if (input.X < left || input.X >= left + LshpView.ButtonWidth) return false;
                    edit(new StaffUniform(role, female));
                    return true;
                }
                return false;
            }
            if (saved) View = new LshpView(settings);
            else Dialogs.Show("Falha ao salvar", "Confira a versão e a permissão de escrita dos arquivos da LSHP.");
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
