using System;
using System.Collections.Generic;

namespace LumenSante.Apps
{
    internal sealed class PhoneWalletEntry
    {
        internal string Id { get; set; }
        internal long Sequence { get; set; }
        internal DateTime TimestampUtc { get; set; }
        internal int Amount { get; set; }
        internal string Description { get; set; }
    }

    internal sealed class PhoneWalletSnapshot
    {
        internal bool Available { get; private set; }
        internal int Balance { get; private set; }
        internal string Error { get; private set; }
        internal IList<PhoneWalletEntry> Transactions { get; private set; }

        internal static PhoneWalletSnapshot Unavailable(string error) => new PhoneWalletSnapshot
        {
            Available = false,
            Error = string.IsNullOrWhiteSpace(error) ? "Carteira indisponível." : error,
            Transactions = new List<PhoneWalletEntry>()
        };

        internal static PhoneWalletSnapshot Create(int balance, IList<PhoneWalletEntry> transactions) => new PhoneWalletSnapshot
        {
            Available = true,
            Balance = balance,
            Transactions = transactions ?? new List<PhoneWalletEntry>()
        };
    }

    // A retained phone context must lose write access as soon as its app exits.
    internal sealed class PhoneAcademics : Academics.IAcademicService
    {
        private Academics.IAcademicService source;
        internal PhoneAcademics(Academics.IAcademicService source) => this.source = source;
        public string DoctorId => source?.DoctorId;
        public string Active => source?.Active;
        public int Count(string course) => source?.Count(course) ?? 0;
        public bool Enroll(string course) => source?.Enroll(course) == true;
        public bool Paused(string course) => source?.Paused(course) == true;
        public bool Pause(string course) => source?.Pause(course) == true;
        public bool Resume(string course) => source?.Resume(course) == true;
        public bool Withdraw(string course) => source?.Withdraw(course) == true;
        public DateTime Now => source?.Now ?? default;
        public DateTime[] Remaining(DateTime now) => source?.Remaining(now) ?? Array.Empty<DateTime>();
        public DateTime NextEvent(DateTime now) => source?.NextEvent(now) ?? default;
        public IReadOnlyList<Academics.EarnedPassive> Passives => source?.Passives;
        public string Grade(string course) => source?.Grade(course) ?? "B";
        public string NextAssessment(string course) => source?.NextAssessment(course);
        public bool NeedsRestart(string course) => source?.NeedsRestart(course) == true;
        public bool Restart(string course) => source?.Restart(course) == true;
        internal void Revoke() => source = null;
    }

    internal interface IPhoneUlsaEvents
    {
        Academics.UlsaEventOffer Offer(DateTime now);
    }

    internal sealed class PhoneUlsaEvents : IPhoneUlsaEvents
    {
        private IPhoneUlsaEvents source;
        internal PhoneUlsaEvents(IPhoneUlsaEvents source) => this.source = source;
        public Academics.UlsaEventOffer Offer(DateTime now) => source?.Offer(now);
        internal void Revoke() => source = null;
    }

    internal sealed class PhoneAppContext
    {
        internal string DoctorId { get; }
        internal string DoctorName { get; }
        internal DateTime? CreatedUtc { get; }
        internal PhoneWalletSnapshot Wallet { get; }

        internal Academics.IAcademicService Academics { get; }
        internal IPhoneUlsaEvents UlsaEvents { get; }
        internal IPhoneNotificationPublisher Notifications { get; }
        internal Ride4u.IRide4uService Ride4u { get; }
        internal AgendaFeed Agenda { get; }
        internal DateTime GameNow { get; }
        internal LshpShift Shift { get; }
        internal PhoneEstates Estates { get; }

        internal PhoneAppContext(string doctorId, string doctorName, PhoneWalletSnapshot wallet, DateTime? createdUtc = null,
            Academics.IAcademicService academics = null, IPhoneNotificationPublisher notifications = null,
            IPhoneUlsaEvents ulsaEvents = null, Ride4u.IRide4uService ride4u = null, AgendaFeed agenda = null, DateTime gameNow = default,
            LshpShift shift = null, PhoneEstates estates = null)
        {
            Estates = estates;
            Academics = academics;
            UlsaEvents = ulsaEvents;
            Ride4u = ride4u;
            Agenda = agenda;
            GameNow = gameNow;
            Shift = shift?.Owner == doctorId ? shift : null;
            Notifications = notifications;
            CreatedUtc = createdUtc;
            DoctorId = doctorId ?? string.Empty;
            DoctorName = doctorName ?? string.Empty;
            Wallet = wallet ?? PhoneWalletSnapshot.Unavailable("Carteira indisponível.");
        }
    }

    internal interface IPhoneAppNavigation
    {
        bool TryGoBack();
    }

    internal interface IPhoneAppDestination
    {
        bool TryOpenDestination(string destination);
    }

    internal interface IPhoneAppView { }

    internal struct PhoneAppInput
    {
        internal int ScrollDirection { get; }

        internal float X { get; }
        internal float Y { get; }
        internal PhoneAppInput(float x, float y, int scrollDirection)
        {
            X = x;
            Y = y;
            ScrollDirection = Math.Sign(scrollDirection);
        }
    }

    internal sealed class PhoneModal
    {
        internal const int Left = 42, Right = 318, ButtonTop = 410, ButtonHeight = 46, Gap = 6;
        internal readonly string Title, Message, Button;
        internal readonly bool Destructive;
        internal readonly Action Confirm, Cancel;
        internal PhoneModal(string title, string message, string button, Action confirm, Action cancel, bool destructive)
        {
            Title = title; Message = message; Button = button;
            Confirm = confirm; Cancel = cancel; Destructive = destructive;
        }
    }

    internal sealed class PhoneDialogs
    {
        internal PhoneModal Current { get; private set; }
        internal void Show(string title, string message, string button = "OK", Action confirm = null,
            Action cancel = null, bool destructive = false) =>
            Current = new PhoneModal(title, message, button, confirm, cancel, destructive);
        internal void Clear() => Current = null;
        internal bool Dismiss()
        {
            var modal = Current;
            if (modal == null) return false;
            Clear();
            modal.Cancel?.Invoke();
            return true;
        }
        internal bool Handle(PhoneAppInput input)
        {
            var modal = Current;
            if (modal == null || input.ScrollDirection != 0 || input.X < PhoneModal.Left || input.X >= PhoneModal.Right ||
                input.Y < PhoneModal.ButtonTop || input.Y >= PhoneModal.ButtonTop + PhoneModal.ButtonHeight) return false;
            if (modal.Confirm != null)
            {
                if (input.X < 180 - PhoneModal.Gap) return Dismiss();
                if (input.X < 180 + PhoneModal.Gap) return false;
            }
            Clear();
            modal.Confirm?.Invoke();
            return true;
        }
    }

    internal interface IPhoneApp : IDisposable
    {
        PhoneDialogs Dialogs { get; }
        string Id { get; }
        string Name { get; }
        IPhoneAppView View { get; }
        void Open(PhoneAppContext context);
        void Update(PhoneAppContext context);
        bool HandleInput(PhoneAppInput input);
        void Back();
        void Close();
    }
}
